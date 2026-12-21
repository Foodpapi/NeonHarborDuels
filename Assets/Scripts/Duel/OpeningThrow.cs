using UnityEngine;

namespace NeonHarbor.Duel
{
    public sealed class OpeningThrow
    {
        public static readonly string[] Hands = { "Rock", "Paper", "Scissors" };
        public string Result { get; private set; } = "Winner chooses who goes first.";
        public int Winner { get; private set; } = -1;
        public bool BotFirst { get; private set; }

        // 0 human, 1 opponent, -1 tie.
        public static int Decide(int human,int bot) =>
            human==bot ? -1 : (human+2)%3==bot ? 0 : 1;

        public void Play(int choice)
        {
            if (Winner!=-1) return;
            int bot=Random.Range(0,3);
            Winner=Decide(choice,bot);
            Result=Hands[choice]+" vs "+Hands[bot]+"   /   ";
            if (Winner<0) Result+="Tie. Throw again.";
            else if (Winner==0) Result+="You win. Choose turn order.";
            else
            {
                BotFirst=Random.Range(0,2)==0;
                Result+=BotFirst ? "Opponent wins and goes first." : "Opponent wins and goes second.";
            }
        }
    }
}
