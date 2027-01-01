namespace ExileAlmanac.Builds.Follow;

/// <summary>The trees and sets read from a guide. No character snapshot is changed by following it.</summary>
public record GuideSheet(int Level, string Class, string Ascendancy, GuideStage[] Stages, GuideGemSet[] GemSets, GuideItemSet[] ItemSets, int OmittedStages);

/// <summary>One of the guide's trees. A missing set index means that Path of Building did not pair one with this tree.</summary>
public record GuideStage(string Title, string TreeVersion, AllocatedPassive[] Passives, int? GemSet, int? ItemSet, WornItem[] Jewels, int UnreadJewels);

/// <summary>A named skill set, including sets no tree pairs with.</summary>
public record GuideGemSet(string Title, GemGroup[] Skills);

/// <summary>A named item set, including sets no tree pairs with.</summary>
public record GuideItemSet(string Title, WornItem[] Items, int UnreadItems);

/// <summary>What came of reading a guide code.</summary>
public record GuideReading(GuideSheet? Guide, string Problem);
