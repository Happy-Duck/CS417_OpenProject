namespace _Sharyq
{
    public class BucketBuddy : PassiveCatcher
    {
        protected override string GetRandomFish()
        {
            // Case is Determined by Level of the item, Upgrading Not Implemented yet
            switch (level)
            {
                case 2: 
                    return RollWeighted(("Salmon", .50f), ("Tuna", .30f), ("Flounder", .20f));
                case 3: 
                    return RollWeighted(("Salmon", .33f), ("Tuna", .33f), ("Flounder", .33f));
                case 4: 
                    return RollWeighted(("Tuna", .50f), ("Flounder", .45f), ("Secret", .05f));
                case 5: 
                    return RollWeighted(("Flounder", .20f), ("Secret", .80f));
                default: 
                    return RollWeighted(("Salmon", .75f), ("Tuna", .25f));
            }
        }
    }
}