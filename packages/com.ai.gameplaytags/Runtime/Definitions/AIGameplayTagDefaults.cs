using AI.GameplayTags;

namespace AI.GameplayTags.Definitions
{
    public static class AIGameplayTagDefaults
    {
        public static readonly AIGameplayTagDefinition[] Definitions =
        {
            new AIGameplayTagDefinition("Faction.Player", "Player faction", "Battle", "Content"),
            new AIGameplayTagDefinition("Faction.Neutral", "Neutral faction", "Battle", "Content"),
            new AIGameplayTagDefinition("Faction.Enemy", "Enemy faction", "Battle", "Rules"),
            new AIGameplayTagDefinition("Faction.Ally", "Player-side ally faction", "Battle", "Rules"),

            new AIGameplayTagDefinition("Unit.Hero.Sample", "Sample hero unit", "Battle", "Content"),
            new AIGameplayTagDefinition("Unit.Enemy.Boss.Sample", "Sample boss unit", "Battle", "Content"),
            new AIGameplayTagDefinition("Unit.Type.Infantry", "Infantry unit type", "Battle", "Rules"),
            new AIGameplayTagDefinition("Unit.Type.Cavalry", "Cavalry unit type", "Battle", "Rules"),
            new AIGameplayTagDefinition("Unit.Trait.Elite", "Elite unit trait", "Battle", "Rules"),
            new AIGameplayTagDefinition("Unit.Trait.Shield", "Shield unit trait", "Battle", "Rules"),
            new AIGameplayTagDefinition("Unit.Trait.Companion", "Companion unit trait", "Battle", "Rules"),
            new AIGameplayTagDefinition("Unit.Trait.EliteEnemy", "Elite enemy trait", "Battle", "Content"),

            new AIGameplayTagDefinition("Board.Movable", "Unit can slide on the battle board", "Battle", "Rules"),
            new AIGameplayTagDefinition("Board.Mergeable", "Unit can merge with matching units", "Battle", "Rules"),
            new AIGameplayTagDefinition("Board.Attackable", "Unit can be attacked by hero actions", "Battle", "Rules"),
            new AIGameplayTagDefinition("Board.Blocking", "Unit blocks board movement", "Battle", "Rules"),
            new AIGameplayTagDefinition("Board.Pierceable", "Unit can be pierced by qualified abilities", "Battle", "Rules"),
            new AIGameplayTagDefinition("Board.Obstacle", "Unit behaves as a board obstacle", "Battle", "Rules"),
            new AIGameplayTagDefinition("Board.Boss", "Unit has boss board behavior", "Battle", "Rules"),

            new AIGameplayTagDefinition("Objective.KillTarget", "Defeating this unit can satisfy a kill objective", "Battle", "Rules"),

            new AIGameplayTagDefinition("State.Battle.Alive", "Alive battle state", "Battle", "Rules"),
            new AIGameplayTagDefinition("State.Battle.Dead", "Dead battle state", "Battle", "Rules"),
            new AIGameplayTagDefinition("State.Control.Stunned", "Stunned control state", "Battle", "Rules"),
            new AIGameplayTagDefinition("State.Control.Frozen", "Frozen control state", "Battle", "Rules"),
            new AIGameplayTagDefinition("State.Control.Immobilized", "Immobilized control state", "Battle", "Rules"),
            new AIGameplayTagDefinition("State.Control.Silenced", "Silenced control state", "Battle", "Rules"),

            new AIGameplayTagDefinition("Buff.AttackUp", "Attack up buff", "Battle", "Rules"),
            new AIGameplayTagDefinition("Buff.MoveRangeUp", "Move range up buff", "Battle", "Rules"),
            new AIGameplayTagDefinition("Buff.Shield", "Shield buff", "Battle", "Rules"),
            new AIGameplayTagDefinition("Buff.KillArmor", "Kill armor buff", "Battle", "Rules"),
            new AIGameplayTagDefinition("Buff.Poison", "Poison buff", "Battle", "Rules"),

            new AIGameplayTagDefinition("Skill.Type.Active", "Active skill type", "Battle", "Rules"),
            new AIGameplayTagDefinition("Skill.Type.Passive", "Passive skill type", "Battle", "Rules"),
            new AIGameplayTagDefinition("Skill.Target.Enemy", "Enemy target skill", "Battle", "Rules"),
            new AIGameplayTagDefinition("Skill.Target.BoardCell", "Board cell target skill", "Battle", "Rules"),
            new AIGameplayTagDefinition("Skill.Sample.Active", "Sample active skill", "Battle", "Content"),
            new AIGameplayTagDefinition("Skill.Sample.NormalAttack", "Sample normal attack skill", "Battle", "Content"),
            new AIGameplayTagDefinition("Skill.Sample.Ultimate", "Sample ultimate skill", "Battle", "Content"),

            new AIGameplayTagDefinition("Equipment.Sample.Weapon", "Sample weapon equipment source", "Battle", "Content"),
            new AIGameplayTagDefinition("Equipment.Sample.Companion", "Sample companion equipment source", "Battle", "Content"),
            new AIGameplayTagDefinition("Item.Sample.Support", "Sample support item source", "Battle", "Content"),
            new AIGameplayTagDefinition("Buff.Sample.Passive", "Sample passive buff source", "Battle", "Content"),
            new AIGameplayTagDefinition("Buff.Pickup.BootsMoveRange", "Boots pickup move range buff source", "Battle", "Content"),
            new AIGameplayTagDefinition("Skill.Boss.WarningLine", "Boss warning line skill source", "Battle", "Content"),
            new AIGameplayTagDefinition("Skill.Boss.GuardMomentum", "Boss guard momentum skill source", "Battle", "Content"),
            new AIGameplayTagDefinition("Skill.Boss.Fervor", "Boss fervor skill source", "Battle", "Content"),
            new AIGameplayTagDefinition("Skill.Boss.SummonWave", "Boss summon wave skill source", "Battle", "Content"),
            new AIGameplayTagDefinition("Item.Test.RangePlusOne", "Test range plus one item source", "Battle", "Test"),

            new AIGameplayTagDefinition("UI.Page.Battle", "Battle page UI tag", "UI", "UI"),
            new AIGameplayTagDefinition("UI.Panel.Loot", "Loot panel UI tag", "UI", "UI"),
        };
    }
}
