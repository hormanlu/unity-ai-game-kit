using AI.GameplayTags;

namespace AI.GameplayAbility
{
    /// <summary>
    /// 单元身份分类。统一覆盖：英雄 / 普通敌人 / 召唤物 / 陷阱 / 障碍 / 敌方独立武将。
    /// 不与 BattleUnitState.UnitType 强绑定，保持 GAS 包对 Battle Core 的零依赖；
    /// 桥接由上层（BattleUnitState.AbilityIds 列表 → AbilitySystem 实例）承担。
    /// </summary>
    public enum UnitFaction
    {
        Neutral = 0,
        Player = 1,
        Enemy = 2
    }

    public enum UnitArchetype
    {
        Hero = 0,
        Minion = 1,
        Summon = 2,
        Trap = 3,
        Obstacle = 4,
        EnemyHero = 5
    }

    /// <summary>
    /// 单元身份。GAS 包对 Unit 的最小数据视图。
    /// 不在战斗逻辑里直接读 BattleUnitState（避免循环依赖），
    /// 上层在创建 AbilitySystem 时把 BattleUnitState 的对应字段拷贝进 UnitIdentity。
    /// </summary>
    public sealed class UnitIdentity
    {
        public int OwnerId { get; }
        public string ContentId { get; }
        public UnitFaction Faction { get; }
        public UnitArchetype Archetype { get; }

        /// <summary>
        /// 整数先手值 0-200。同回合多个单位行动顺序由它决定；平局回退到 2048 滑动方向 Tile 索引。
        /// 见 Docs/Design/Systems/心流与打击感.md "先手值系统"。
        /// </summary>
        public int Initiative { get; }

        public AIGameplayTag[] StaticTags { get; }

        public UnitIdentity(
            int ownerId,
            string contentId,
            UnitFaction faction,
            UnitArchetype archetype,
            int initiative,
            AIGameplayTag[] staticTags = null)
        {
            OwnerId = ownerId;
            ContentId = contentId ?? string.Empty;
            Faction = faction;
            Archetype = archetype;
            Initiative = System.Math.Clamp(initiative, 0, 200);
            StaticTags = staticTags ?? System.Array.Empty<AIGameplayTag>();
        }
    }
}
