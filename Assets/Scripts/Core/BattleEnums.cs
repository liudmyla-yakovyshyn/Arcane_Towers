namespace ArcaneTowers.Core
{
    public enum Team
    {
        Blue = 0, // Гравець (нижня половина арени)
        Red = 1   // ШІ-противник (верхня половина арени)
    }

    public enum Lane
    {
        Left = 0,
        Right = 1
    }

    public enum TargetDomain
    {
        GroundOnly = 0,
        GroundAndAir = 1,
        BuildingsOnly = 2
    }

    public enum CardType
    {
        Troop = 0,
        Building = 1,
        Spell = 2
    }

    public enum SpellEffectKind
    {
        DamageMeteor = 0, // Вогняна куля (обов'язкова)
        HealAura = 1,     // Лікування (обов'язкова)
        FreezeStorm = 2   // Крижана Буря (нова механіка заморозки!)
    }

    public enum UnitArchetype
    {
        Warrior,       // Воїн (обов'язковий)
        Archer,        // Лучник (обов'язковий)
        Golem,         // Голем (обов'язковий)
        ArcaneDrone,   // Дрон (обов'язковий)
        ChargeRider,   // Золотий Паладин (нова механіка розгону x2!)
        Phoenix,       // Вогняний Фенікс (нова механіка відродження з яйця!)
        PhoenixEgg     // Сяюче Вогняне Яйце Фенікса
    }

    public enum TowerKind
    {
        PrincessLeft,
        PrincessRight,
        King
    }

    public enum ProjectileKind
    {
        None,
        Arrow,
        Cannonball,
        Plasma,
        ArcaneOrb,
        Fireball
    }

    public enum AIDifficulty
    {
        Normal = 0,   // Звичайний
        Tactical = 1, // Тактичний
        Master = 2    // Майстер
    }

    public enum AppEnvironmentMode
    {
        Production = 0,
        Development = 1,
        Testing = 2
    }

    public enum GameScreenState
    {
        Splash,
        MainMenu,
        Battle,
        Paused,
        GameOver
    }

    public enum MatchResult
    {
        None,
        Victory,
        Defeat,
        Draw
    }
}
