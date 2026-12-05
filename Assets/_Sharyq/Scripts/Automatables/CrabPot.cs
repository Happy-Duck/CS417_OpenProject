namespace _Sharyq
{
    public class CrabPot : PassiveCatcher
    {
        protected override string GetRandomFish()
        {
            switch (level)
            {
                case 1:  
                    return RollWeighted(("Crab", .80f), ("Shrimp", .20f));
                case 2:  
                    return RollWeighted(("Crab", .60f), ("Scallop", .40f));
                default: 
                    return RollWeighted(("Crab", .40f), ("Shrimp", .50f), ("Scallop", .10f));
            }
        }
    }
}