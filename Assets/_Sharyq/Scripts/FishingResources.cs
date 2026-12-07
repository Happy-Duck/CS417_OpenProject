using System.Collections.Generic;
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

        //Achievements
        private bool diversePortfolio = false;
        private bool mrKrabs = false;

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

            salmon.Value = 0;
            tuna.Value = 0;
            flounder.Value = 0;
            crab.Value = 0;

            shrimp.Value = 0;
            scallop.Value = 0;
            seaweed.Value = 0;
            secret.Value = 0;
        }

        private void Update()
        {
            if (!diversePortfolio && salmon.Value > 0 && tuna.Value > 0 && flounder.Value > 0)
            {
                diversePortfolio = true;
                am.CompleteAchievement("Diverse Portfolio");
            }

            if (!mrKrabs && (crab.Value > 0 || shrimp.Value > 0 || scallop.Value > 0))
            {
                mrKrabs = true;
                am.CompleteAchievement("Mr Krabs");
            }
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