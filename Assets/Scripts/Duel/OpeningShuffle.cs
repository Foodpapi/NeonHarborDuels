using System;

namespace NeonHarbor.Duel
{
    public static class OpeningShuffle
    {
        // Independent of frame time and Unity's global random state.
        public static Random FreshRandom() => new Random(Guid.NewGuid().GetHashCode());

        public static uint[] MainDeck(uint[] source, Random random)
        {
            var deck = (uint[])source.Clone();
            for (int i=deck.Length-1; i>0; i--)
            {
                int j=random.Next(i+1);
                (deck[i],deck[j])=(deck[j],deck[i]);
            }
            return deck;
        }
    }
}
