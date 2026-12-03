namespace SportSphere.Models
{
    public enum MatchEventType
    {
        //Football
        Goal =1,
        OwnGoal = 2,
        YellowCard = 3,
        RedCard = 4,
        Substitution = 5,

        //Cricket
        CricketDelivery = 6,

        //Basketball
        BasketballScore = 7,
        BasketballFoul = 8,
        BasketBallSubstitution = 9,
        Timeout = 10,

        //Commom Match events
        PeriodStarted =11,
        PeriodEnded =12

    }
}
