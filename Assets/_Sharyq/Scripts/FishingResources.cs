using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using Shared;

namespace _Sharyq
{
    /// <summary>
    /// Manager for Fishing Resources, where to access them,
    /// use this component in scripts to access resources indiscriminately
    /// </summary>
    public class FishingResources : MonoBehaviour
    {
        // The resources, can use the individual scriptable objects to access this resource
        [SerializeField] private Resource bait;
        [SerializeField] private Resource salmon;
        [SerializeField] private Resource tuna;
        [SerializeField] private Resource flounder;
        [SerializeField] private Resource crab;
        [SerializeField] private Resource shrimp;
        [SerializeField] private Resource scallop;
        [SerializeField] private Resource seaweed;
        [SerializeField] private Resource secret;

        private readonly Dictionary<string, Resource> byName = new();
        private AchievementsManager am;

        // Debug
        [Header("Debug")]
        [SerializeField] private bool debug;
        [SerializeField] private TMP_Text debugText;
        private readonly StringBuilder sb = new();

        // Achievements
        private bool diversePortfolio = false;
        private bool mrKrabs = false;
        private float salmonInit;
        private float tunaInit;
        private float flounderInit;

        private void Awake()
        {
            byName["Bait"] = bait;
            byName["Salmon"] = salmon;
            byName["Tuna"] = tuna;
            byName["Flounder"] = flounder;
            byName["Crab"] = crab;
            byName["Shrimp"] = shrimp;
            byName["Scallop"] = scallop;
            byName["Seaweed"] = seaweed;
            byName["Secret"] = secret;
        }

        private void Start()
        {
            am = AchievementsManager.Instance;
            bait.Value = 10;

            salmonInit = salmon.Value;
            tunaInit = tuna.Value;
            flounderInit = flounder.Value;
            Debug.Log(salmonInit);

            //salmon.Value = 10;
            //tuna.Value = 10;
            //flounder.Value = 10;
            //crab.Value = 0;

            //shrimp.Value = 0;
            //scallop.Value = 0;
            //seaweed.Value = 0;
            //secret.Value = 0;
        }

        private void Update()
        {
            if (!diversePortfolio && salmon.Value > salmonInit && tuna.Value > tunaInit && flounder.Value > flounderInit)
            {
                Debug.Log("Salmon:" + salmon.Value);
                diversePortfolio = true;
                am.CompleteAchievement("Diverse Portfolio");
            }
            if (!diversePortfolio && salmon.Value > salmon.Value && debug)
            {
                diversePortfolio = true;
                am.CompleteAchievement("Diverse Portfolio");
            }

            if (!mrKrabs && (crab.Value > 0 || shrimp.Value > 0 || scallop.Value > 0))
            {
                mrKrabs = true;
                am.CompleteAchievement("Mr Krabs");
            }

            UpdateDebugText();
        }

        /// <summary>
        /// Writes every resource count to the debug text field while debug is enabled.
        /// Hides the field when debug is off.
        /// </summary>
        private void UpdateDebugText()
        {
            if (debugText == null) return;

            // Keep the text object in sync with the debug toggle
            if (debugText.gameObject.activeSelf != debug)
                debugText.gameObject.SetActive(debug);

            if (!debug) return;

            sb.Clear();
            foreach (var kvp in byName)
            {
                float value = kvp.Value != null ? kvp.Value.Value : 0f;
                sb.Append(kvp.Key).Append(": ").Append(value.ToString("F0")).Append('\n');
            }
            debugText.text = sb.ToString();
        }

        /// <summary>
        /// Method that uses a string and returns the appropriate resource
        /// </summary>
        /// <param name="resourceName"></param>
        /// <param name="resource"></param>
        /// <returns>if it worked</returns>
        public bool TryGet(string resourceName, out Resource resource)
        {
            return byName.TryGetValue(resourceName, out resource) && resource != null;
        }
    }
}