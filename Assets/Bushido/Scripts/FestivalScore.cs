using System;

namespace Bushido
{
    // A qualifying stroke earns at most one petal, even across multiple input frames.
    public sealed class FestivalScore
    {
        public const int Target = 280;
        public const float ApexSpeed = 1.15f;
        public int Points { get; private set; }
        public int Petals { get; private set; }
        public float RushLeft { get; private set; }
        public int StrokeCuts { get; private set; }
        public int BestSweep { get; private set; }
        public int BestChain { get; private set; }
        public int Chain { get; private set; }
        public float ChainLeft { get; private set; }
        public int GongHits { get; private set; }
        int lastGongStroke = -1;
        int currentStroke = -1;
        float firstCutTime;
        bool paidPetal;
        int spoiledStroke = -1;

        public void Tick(float seconds)
        {
            RushLeft = Math.Max(0f, RushLeft - seconds);
            ChainLeft = Math.Max(0f, ChainLeft - seconds);
            if (ChainLeft == 0) Chain = 0;
        }

        public bool StrikeGong(int stroke)
        {
            if (lastGongStroke == stroke) return false;
            lastGongStroke = stroke;
            GongHits++;
            Points += GongHits % 3 == 0 ? 30 : 10;
            return true;
        }

        public void GoldenBonus() => Points += RushLeft > 0 ? 60 : 30;

        public void HitBomb(int stroke)
        {
            spoiledStroke = stroke;
            Petals = 0;
            Chain = 0;
            ChainLeft = 0;
            RushLeft = 0f;
            Points = Math.Max(0, Points - 25);
        }

        public void Cut(int stroke, float time, bool apex, bool scoreChains = false)
        {
            if (stroke != currentStroke)
            {
                currentStroke = stroke;
                StrokeCuts = 0;
                firstCutTime = time;
                paidPetal = false;
            }
            bool sweeping = time - firstCutTime <= .45f;
            StrokeCuts++;
            int sweepBonus = sweeping && StrokeCuts >= 3 ? 15 : 0;
            if (sweeping && stroke != spoiledStroke)
            {
                BestSweep = Math.Max(BestSweep, StrokeCuts);
                if (scoreChains && StrokeCuts == 3)
                {
                    Chain++;
                    BestChain = Math.Max(BestChain, Chain);
                    ChainLeft = 6f;
                    sweepBonus += 10 * Math.Min(Chain - 1, 5);
                }
            }
            Points += (10 + (apex ? 10 : 0) + sweepBonus) * (RushLeft > 0 ? 2 : 1);
            if (RushLeft > 0 || paidPetal || stroke == spoiledStroke || (!apex && sweepBonus == 0)) return;
            paidPetal = true;
            if (++Petals == 3)
            {
                Petals = 0;
                RushLeft = 5f;
            }
        }
    }
}
