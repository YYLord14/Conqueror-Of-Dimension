using System;

namespace ConquerorOfDimension
{
    public enum GamePhase
    {
        Lobby,
        Draft,
        InitialPlacement,
        Planning,
        BattleResolution,
        GameOver
    }

    public enum AllianceMode
    {
        FreeForAll,
        Teams1v1,
        Teams2v2,
        Teams3v3,
        Teams4v4,
        Teams2v2v2
    }

    public enum SettlementType
    {
        Capital,    // Başkent: 2x2, 65 slot
        Village,    // Köy: 2x2, 20 slot
        Town,       // Kasaba: 3x3, 35 slot
        City,       // Şehir: 2x2, 50 slot
        Fortress,   // Kale: 1x2, 10 slot
        Harbor      // Liman: 1x2, 10 slot, +18 gemi kapasitesi
    }

    public enum BuildingCategory
    {
        Economy,
        Social,
        Naval,
        Military,
        Political,
        ResourceConversion
    }

    public enum ResourceType
    {
        Wood,
        Food,
        Stone,
        Iron,
        Gold
    }

    public enum UnitClass
    {
        Infantry,   // Yaya
        Cavalry,    // Atlı
        Ranged,     // Menzilli
        Machine     // Makine (Kuşatma)
    }

    public enum UnitRoleTag
    {
        None,
        Swordsman,  // Kılıçlı
        Spearman,   // Mızraklı / Kargıcı
        Shielded,   // Kalkanlı
        Axeman,     // Baltalı
        Archer,     // Okçu / Arbaletçi
        Cavalry,    // Süvari
        Siege       // Kuşatma Makinesi
    }

    public enum ShipType
    {
        TransportShip,
        LargeCargoShip,
        PatrolShip,
        Warship,
        Flagship
    }

    public enum WallType
    {
        WoodenWall,
        WoodenGate,
        StoneWall,
        StoneGate,
        IronPortcullisGate
    }

    public enum TreatyType
    {
        Alliance,
        Ceasefire,
        Trade,
        MilitaryAccess,
        War
    }

    public enum MapPreset
    {
        HorizontalIsland8 = 0,
        KidneyCrescent12 = 1,
        TwinContinents16 = 2,
        LargeLAndIslands24 = 3,
        TutorialIsland2 = 4
    }
}
