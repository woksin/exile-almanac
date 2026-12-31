using System.IO.Compression;
using System.Text;

namespace ExileAlmanac.Specs.Builds;

/// <summary>An invented character, in the shape Path of Building 2 writes.</summary>
static class PobExport
{
    public const string Xml = """
        <?xml version="1.0" encoding="UTF-8"?>
        <PathOfBuilding2>
          <Build level="72" className="Witch" ascendClassName="None" mainSocketGroup="2" viewMode="TREE">
            <PlayerStat stat="Life" value="1850"/>
            <PlayerStat stat="TotalDPS" value="12345.5"/>
            <PlayerStat stat="Broken" value="inf"/>
          </Build>
          <Items activeItemSet="2">
            <Item id="1">
        			Rarity: RARE
        Doom Whorl
        Sapphire Ring
        Unique ID: abc
        Prefix: {range:0.5}IncreasedLife5
        Item Level: 81
        LevelReq: 60
        Implicits: 1
        {tags:cold}+29% to Cold Resistance
        {crafted}{range:0.5}+(80-90) to maximum Life
              <ModRange id="1" range="0.5"/>
            </Item>
            <Item id="2">
        			Rarity: UNIQUE
        Invented Hood
        Felt Cap
        Variant: Old
        Variant: New
        Selected Variant: 2
        Implicits: 0
        {variant:1}+10 to Spirit
        {variant:2}+20 to Spirit
            </Item>
            <ItemSet id="1"><Slot name="Helmet" itemId="1"/></ItemSet>
            <ItemSet id="2"><Slot name="Ring 1" itemId="1"/><Slot name="Helmet" itemId="2"/><Slot name="Boots" itemId="0"/></ItemSet>
          </Items>
          <Notes>
        		^xFF0000Swap boots at 75
          </Notes>
          <Skills activeSkillSet="1">
            <SkillSet id="1">
              <Skill enabled="true"><Gem nameSpec="Frost Bomb" gemId="Metadata/Items/Gems/SkillGemFrostBomb" level="9" quality="0" enabled="true"/></Skill>
              <Skill enabled="true">
                <Gem nameSpec="Wide Reach" gemId="Metadata/Items/Gems/SupportGemWideReach" level="1" quality="0" enabled="true"/>
                <Gem nameSpec="Comet" gemId="Metadata/Items/Gems/SkillGemComet" level="17" quality="10" enabled="true"/>
              </Skill>
              <Skill enabled="true" removed="true"><Gem nameSpec="Gone" level="1" quality="0" enabled="true"/></Skill>
            </SkillSet>
            <SkillSet id="2"><Skill enabled="true"><Gem nameSpec="Other" level="1" quality="0" enabled="true"/></Skill></SkillSet>
          </Skills>
          <Tree activeSpec="2">
            <Spec treeVersion="0_1" nodes="7,8,9"/>
            <Spec treeVersion="0_4" nodes="30,10,20"><WeaponSet1 nodes="20"/><Sockets><Socket nodeId="30" itemId="0"/></Sockets></Spec>
          </Tree>
        </PathOfBuilding2>
        """;

    public static string Code(string xml = Xml, bool header = true)
    {
        using var target = new MemoryStream();
        using (Stream packed = header ? new ZLibStream(target, CompressionLevel.Optimal, true) : new DeflateStream(target, CompressionLevel.Optimal, true))
            packed.Write(Encoding.UTF8.GetBytes(xml));
        return Convert.ToBase64String(target.ToArray()).Replace('+', '-').Replace('/', '_');
    }
}
