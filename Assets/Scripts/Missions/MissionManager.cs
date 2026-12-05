
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class MissionManager : MonoBehaviour
{
    public static MissionManager Instance { get; private set; }

    [Serializable]
    public class ItemRequirement
    {
        public string itemId;
        public string displayName;
    }

    [Serializable]
    public class MissionObjective
    {
        public string id;
        public string title;

        [TextArea(2, 4)]
        public string description;

        [TextArea(1, 2)]
        public string completionMessage;

        [Min(1)]
        public int requiredInteractions = 1;

        public List<ItemRequirement> requiredItems =
            new List<ItemRequirement>();

        [HideInInspector]
        public int interactionProgress;

        [HideInInspector]
        public List<string> collectedItemIds =
            new List<string>();
    }

    [Header("Mission Objectives")]
    [SerializeField]
    private List<MissionObjective> objectives =
        new List<MissionObjective>
        {
            new MissionObjective
            {
                id = "inspect_wreckage",
                title = "Investigate the Crash Site",
                description = "Inspect the damaged wreckage and search for useful equipment.",
                completionMessage = "Crash site investigated!",
                requiredInteractions = 1
            },

            new MissionObjective
            {
                id = "discover_camp",
                title = "Discover the Abandoned Camp",
                description = "Explore the jungle and investigate the abandoned campsite.",
                completionMessage = "Abandoned camp discovered!",
                requiredInteractions = 1
            },

            new MissionObjective
            {
                id = "collect_radio_components",
                title = "Collect Radio Components",
                description = "Find the three missing communication components.",
                completionMessage = "All radio components collected!",
                requiredItems = new List<ItemRequirement>
                {
                    new ItemRequirement
                    {
                        itemId = "circuit_board",
                        displayName = "Circuit Board"
                    },
                    new ItemRequirement
                    {
                        itemId = "antenna_cable",
                        displayName = "Antenna Cable"
                    },
                    new ItemRequirement
                    {
                        itemId = "power_module",
                        displayName = "Power Module"
                    }
                }
            },

            new MissionObjective
            {
                id = "restore_power",
                title = "Restore the Power Supply",
                description = "Find the generator and restore its power.",
                completionMessage = "Power supply restored!",
                requiredInteractions = 1
            },

            new MissionObjective
            {
                id = "repair_radio",
                title = "Repair the Communication Radio",
                description = "Install the circuit board, antenna cable and power module.",
                completionMessage = "Communication radio repaired!",
                requiredInteractions = 1,

                requiredItems = new List<ItemRequirement>
                {
                    new ItemRequirement
                    {
                        itemId = "circuit_board",
                        displayName = "Circuit Board"
                    },
                    new ItemRequirement
                    {
                        itemId = "antenna_cable",
                        displayName = "Antenna Cable"
                    },
                    new ItemRequirement
                    {
                        itemId = "power_module",
                        displayName = "Power Module"
                    }
                }
            },

            new MissionObjective
            {
                id = "transmit_signal",
                title = "Transmit the Rescue Signal",
                description = "Activate the radio and contact the outside world.",
                completionMessage = "Rescue signal successfully transmitted!",
                requiredInteractions = 1
            }
        };

    [Header("Mission UI")]
    [SerializeField] private TMP_Text objectiveTitleText;
    [SerializeField] private TMP_Text objectiveDescriptionText;
    [SerializeField] private TMP_Text objectiveProgressText;
    [SerializeField] private TMP_Text notificationText;

    private int currentObjectiveIndex;
    private bool missionCompleted;
    private float notificationTimer;

    [SerializeField] private float notificationDuration = 4f;

    // Other systems (checkpoints, lights, hazards) listen to this.
    public event Action<string> ObjectiveCompleted;

    public int CurrentObjectiveIndex => currentObjectiveIndex;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        currentObjectiveIndex = 0;
        missionCompleted = false;

        foreach (MissionObjective objective in objectives)
        {
            objective.interactionProgress = 0;
            objective.collectedItemIds.Clear();
        }

        RefreshUI();

        ShowNotification("Mission started: The Awakening");
    }

    private void Update()
    {
        if (notificationTimer <= 0f)
            return;

        notificationTimer -= Time.deltaTime;

        if (notificationTimer <= 0f && notificationText != null)
            notificationText.text = "";
    }

    // Used when a challenge is failed, e.g. wrong breaker order.
    public void ResetCurrentObjective(string reason)
    {
        if (missionCompleted)
            return;

        MissionObjective objective = objectives[currentObjectiveIndex];
        objective.interactionProgress = 0;
        objective.collectedItemIds.Clear();
        RefreshUI();
        ShowNotification(reason);
    }

    public bool IsMissionCompleted()
    {
        return missionCompleted;
    }

    public bool IsCurrentObjective(string objectiveId)
    {
        if (missionCompleted ||
            currentObjectiveIndex >= objectives.Count)
        {
            return false;
        }

        return objectives[currentObjectiveIndex].id ==
               objectiveId;
    }

    // Used by MissionInteractable objects.
    public bool CanAddProgress(string objectiveId)
    {
        if (!IsCurrentObjective(objectiveId))
            return false;

        MissionObjective objective =
            objectives[currentObjectiveIndex];

        // Collection objectives must use unique item IDs.
        return objective.requiredItems.Count == 0;
    }
    // Checks whether an item can be collected or installed
    // for the currently active objective.
    public bool CanCollectItem(string objectiveId, string itemId)
    {
        if (!IsCurrentObjective(objectiveId) ||
            string.IsNullOrWhiteSpace(itemId))
        {
            return false;
        }

        MissionObjective objective =
            objectives[currentObjectiveIndex];

        if (objective.requiredItems.Count == 0)
            return false;

        bool itemRequired = false;

        foreach (ItemRequirement item in objective.requiredItems)
        {
            if (item.itemId == itemId)
            {
                itemRequired = true;
                break;
            }
        }

        return itemRequired &&
            !objective.collectedItemIds.Contains(itemId);
    }

    public bool AddProgress(string objectiveId, int amount = 1)
    {
        if (!CanAddProgress(objectiveId) || amount <= 0)
            return false;

        MissionObjective objective =
            objectives[currentObjectiveIndex];

        objective.interactionProgress = Mathf.Min(
            objective.interactionProgress + amount,
            objective.requiredInteractions
        );

        if (objective.interactionProgress >=
            objective.requiredInteractions)
        {
            CompleteCurrentObjective();
        }
        else
        {
            RefreshUI();

            ShowNotification(
                $"Progress: {objective.interactionProgress}/" +
                $"{objective.requiredInteractions}"
            );
        }

        return true;
    }

    // Used by MissionCollectible objects.
    
    public bool TryCollectItem(
        string objectiveId,
        string itemId,
        string displayName,
        string actionVerb = "Collected")
    {
        // Validate before modifying the collected items list.
        if (!CanCollectItem(objectiveId, itemId))
            return false;

        MissionObjective objective =
            objectives[currentObjectiveIndex];

        // Add the item exactly once.
        objective.collectedItemIds.Add(itemId);

        int collected = objective.collectedItemIds.Count;
        int required = objective.requiredItems.Count;

        Debug.Log($"Collected {itemId}: {collected}/{required}");

        RefreshUI();

        if (collected >= required)
        {
            CompleteCurrentObjective();
        }
        else
        {
            ShowNotification(
                $"{actionVerb}: {displayName} ({collected}/{required})"
            );
        }

        return true;
    }


    private void CompleteCurrentObjective()
    {
        MissionObjective completed =
            objectives[currentObjectiveIndex];

        ShowNotification(completed.completionMessage);

        Debug.Log("Objective completed: " + completed.title);

        currentObjectiveIndex++;
        ObjectiveCompleted?.Invoke(completed.id);

        if (currentObjectiveIndex >= objectives.Count)
        {
            missionCompleted = true;

            RefreshUI();

            ShowNotification(
                "MISSION COMPLETE! Rescue signal transmitted!"
            );

            Debug.Log("LAST SIGNAL: MISSION COMPLETE!");

            if (GameManager.Instance != null)
                GameManager.Instance.CompleteMission();
            return;
        }

        RefreshUI();
    }

    private void RefreshUI()
    {
        if (missionCompleted)
        {
            if (objectiveTitleText != null)
                objectiveTitleText.text = "MISSION COMPLETE";

            if (objectiveDescriptionText != null)
                objectiveDescriptionText.text =
                    "You successfully transmitted the rescue signal.";

            if (objectiveProgressText != null)
                objectiveProgressText.text =
                    "ALL OBJECTIVES COMPLETED";

            return;
        }

        if (currentObjectiveIndex >= objectives.Count)
            return;

        MissionObjective current =
            objectives[currentObjectiveIndex];

        if (objectiveTitleText != null)
        {
            objectiveTitleText.text =
                $"OBJECTIVE {currentObjectiveIndex + 1}/" +
                $"{objectives.Count} - {current.title}";
        }

        if (objectiveDescriptionText != null)
        {
            objectiveDescriptionText.text =
                current.description;
        }

        if (objectiveProgressText == null)
            return;

        if (current.requiredItems.Count > 0)
        {
            string progress =
                $"Components: {current.collectedItemIds.Count}/" +
                $"{current.requiredItems.Count}\n";

            foreach (ItemRequirement item in current.requiredItems)
            {
                bool collected =
                    current.collectedItemIds.Contains(item.itemId);

                progress += collected ? "✓ " : "○ ";
                progress += item.displayName + "\n";
            }

            objectiveProgressText.text = progress;
        }
        else
        {
            objectiveProgressText.text =
                $"Progress: {current.interactionProgress}/" +
                $"{current.requiredInteractions}";
        }
    }

    private void ShowNotification(string message)
    {
        if (notificationText != null)
        {
            notificationText.text = message;
            notificationTimer = notificationDuration;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
