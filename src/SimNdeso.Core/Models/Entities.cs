namespace SimNdeso.Core.Models;

public sealed class Villager
{
    public int Id { get; init; }
    public string Name { get; set; } = "";
    public string FamilyName { get; set; } = "";
    public int Age { get; set; }
    public Profession Profession { get; set; }
    public int HomeX { get; set; }
    public int HomeY { get; set; }
    public int WorkX { get; set; }
    public int WorkY { get; set; }
    public float PosX { get; set; }
    public float PosY { get; set; }
    public float TargetX { get; set; }
    public float TargetY { get; set; }
    public float Speed { get; set; } = 1.6f;
    public float Education { get; set; } = 55f;
    public float Health { get; set; } = 80f;
    public float Faith { get; set; } = 72f;
    public float Happiness { get; set; } = 74f;
    public float SocialBond { get; set; } = 70f;
    public VillagerState State { get; set; } = VillagerState.Walking;
    public float StateTimer { get; set; }
    public float WalkPhase { get; set; }
    /// <summary>Isometric movement facing: 0=SE (down-right), 1=SW (down-left), 2=NW (up-left), 3=NE (up-right).</summary>
    public byte FacingDir { get; set; }
    public bool IsMoving { get; set; }
    public int RwId { get; set; } = 1;
}

public sealed class MysticalEntity
{
    public int Id { get; init; }
    public MysticalCreatureType Type { get; set; }
    public float PosX { get; set; }
    public float PosY { get; set; }
    public float TargetX { get; set; }
    public float TargetY { get; set; }
    public float Health { get; set; } = 100f;
    public float AnimPhase { get; set; }
    /// <summary>Isometric movement facing: 0=SE, 1=SW, 2=NW, 3=NE.</summary>
    public byte FacingDir { get; set; }
    public float AgeSeconds { get; set; }
    public int OriginRw { get; set; } = 4;
    public bool Active { get; set; } = true;
}

public static class IsoDirectionMath
{
    public const byte SE = 0; // +gx (screen down-right)
    public const byte SW = 1; // +gy (screen down-left)
    public const byte NW = 2; // -gx (screen up-left)
    public const byte NE = 3; // -gy (screen up-right)

    /// <summary>
    /// Converts a grid-space velocity vector (dx, dy) into exact 4-way isometric facing
    /// matching IsoMath (screenX = (gx - gy)*64, screenY = (gx + gy)*32).
    /// </summary>
    public static byte FromGridDelta(float dx, float dy, byte fallback = SE)
    {
        if (dx * dx + dy * dy < 1e-6f) return fallback;
        float sdx = dx - dy;
        float sdy = dx + dy;
        if (sdy >= 0f)
            return sdx >= 0f ? SE : SW;
        return sdx >= 0f ? NE : NW;
    }

    /// <summary>Returns true when the facing points screen-left (SW or NW).</summary>
    public static bool IsFacingLeft(byte isoDir) => isoDir is SW or NW;
}

public sealed class RarePhenomenonState
{
    public RarePhenomenonType ActiveType { get; set; } = RarePhenomenonType.None;
    public float UfoX { get; set; }
    public float UfoY { get; set; }
    public float TargetX { get; set; }
    public float TargetY { get; set; }
    public float DurationRemaining { get; set; }
    public float BeamProgress { get; set; }
    public int CattleAbducted { get; set; }
    public int CropCirclesCreated { get; set; }
}

public sealed class ActiveDisasterState
{
    public DisasterType Type { get; set; } = DisasterType.None;
    public float DurationRemaining { get; set; }
    public float Severity { get; set; }
    public int EpicenterX { get; set; }
    public int EpicenterY { get; set; }
    public string HeadlineId { get; set; } = "";
    public string HeadlineEn { get; set; } = "";
}

public sealed class ActiveCulturalEventState
{
    public CulturalEventType Type { get; set; }
    public bool IsActive { get; set; }
    public float DurationRemaining { get; set; }
    public int CenterX { get; set; }
    public int CenterY { get; set; }
}

public sealed class RwStatus
{
    public int RwId { get; init; }
    public string NameId { get; init; } = "";
    public string NameEn { get; init; } = "";
    public int Population { get; set; }
    public int BuildingCount { get; set; }
    public float AsphaltCoverage { get; set; }    // 0..100
    public float LightingCoverage { get; set; }   // 0..100
    public float IrrigationCoverage { get; set; } // 0..100
    public float MysticalThreat { get; set; }     // 0..100
    public bool HasMushollaOrMasjid { get; set; }
    public bool HasSportsField { get; set; }
    public float Satisfaction { get; set; } = 70f;
    public List<string> DemandsId { get; } = [];
    public List<string> DemandsEn { get; } = [];
}

public sealed class CommodityMarketEntry
{
    public const int HistoryLength = 20;
    public CommodityType Type { get; init; }
    public long BasePrice { get; init; }
    public long CurrentPrice { get; set; }
    public long PreviousPrice { get; set; }
    public int SupplyUnits { get; set; }
    public float DemandFactor { get; set; } = 1f;
    public long[] PriceHistory { get; } = new long[HistoryLength];
    public int HistoryCount { get; set; }

    public float TrendPercent => PreviousPrice <= 0 ? 0f : (CurrentPrice - PreviousPrice) * 100f / PreviousPrice;

    public void PushHistory(long price)
    {
        if (HistoryCount < HistoryLength)
        {
            PriceHistory[HistoryCount++] = price;
        }
        else
        {
            Array.Copy(PriceHistory, 1, PriceHistory, 0, HistoryLength - 1);
            PriceHistory[HistoryLength - 1] = price;
        }
    }
}

public sealed class GossipEntry
{
    public int Id { get; init; }
    public string TimeLabel { get; init; } = "";
    public string SenderName { get; init; } = "";
    public string SenderBadge { get; init; } = "";
    public string MessageId { get; init; } = "";
    public string MessageEn { get; init; } = "";
    public GossipCategory Category { get; init; }
    public float ImpactHappiness { get; init; }
    public bool CanClarify { get; set; }
    public bool Clarified { get; set; }
}

public sealed class CandidateInfo
{
    public string Name { get; init; } = "";
    public CandidateArchetype Archetype { get; init; }
    public string TitleId { get; init; } = "";
    public string TitleEn { get; init; } = "";
    public string SloganId { get; init; } = "";
    public string SloganEn { get; init; } = "";
    public float VoteShare { get; set; }
    public string ColorHex { get; init; } = "#D9A441";
}

public sealed class PilkadesState
{
    public int NextElectionYear { get; set; } = 2;
    public int TermsWon { get; set; } = 1;
    public int CampaignCooldownDays { get; set; }
    public float PlayerApproval { get; set; } = 68f;
    public string LastResultId { get; set; } = "Baru dilantik sebagai Kepala Desa!";
    public string LastResultEn { get; set; } = "Newly inaugurated as Village Head!";
    public List<CandidateInfo> Candidates { get; } = [];
}

public sealed class DecisionChoice
{
    public string Id { get; init; } = "";
    public string LabelId { get; init; } = "";
    public string LabelEn { get; init; } = "";
    public string EffectHintId { get; init; } = "";
    public string EffectHintEn { get; init; } = "";
    public long MoneyDelta { get; init; }
    public float HappinessDelta { get; init; }
    public float MoralityDelta { get; init; }
    public float SecurityDelta { get; init; }
    public float ApprovalDelta { get; init; }
    public bool BanishSpirits { get; init; }
    public bool ClearDisaster { get; init; }
}

public sealed class DecisionEvent
{
    public string Id { get; init; } = "";
    public string TagId { get; init; } = "";
    public string TagEn { get; init; } = "";
    public string TitleId { get; init; } = "";
    public string TitleEn { get; init; } = "";
    public string BodyId { get; init; } = "";
    public string BodyEn { get; init; } = "";
    public bool UseMysticalArtwork { get; init; }
    public List<DecisionChoice> Choices { get; } = [];
}

public sealed class EndGameProgress
{
    public EndGamePath Path { get; init; }
    public float ProgressPercent { get; set; }
    public bool Unlocked { get; set; }
    public string RequirementSummaryId { get; set; } = "";
    public string RequirementSummaryEn { get; set; } = "";
}

public sealed class BudgetLedger
{
    public long TaxHousing { get; set; }
    public long TaxCommerce { get; set; }
    public long HarvestAndFish { get; set; }
    public long GreyZoneCut { get; set; }
    public long TourismAndEvents { get; set; }
    public long TotalUpkeep { get; set; }
    public long TuyulLoss { get; set; }
    public long NetDaily => TaxHousing + TaxCommerce + HarvestAndFish + GreyZoneCut + TourismAndEvents - TotalUpkeep - TuyulLoss;
}
