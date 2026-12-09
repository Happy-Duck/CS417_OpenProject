using _Sharyq;
namespace Osmond
{
    public class FishStats 
    {
        public int perfectCount = 0;
        public int goodCount = 0;
        public int failCount = 0;

        public void AddCount(CatchRank rank)
        {
            switch (rank)
            {
                case CatchRank.Perfect:
                    perfectCount++;
                    break;
                case CatchRank.Good:
                    goodCount++;
                    break;
                case CatchRank.Failure:
                    failCount++;
                    break;
            }
        }
    }
}

