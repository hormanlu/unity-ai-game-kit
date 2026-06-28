namespace AI.Affix
{
    /// <summary>
    /// IAffixSource 查询上下文。轻量 POCO，无引擎依赖。
    ///
    /// 字段口径只暴露聚合阶段需要的最小子集：
    /// - UnitId / UnitType ：稳定身份；UnitType 用 string，避免依赖任何业务 enum
    /// - ContentId         ：hero_id / enemy_id / item_id / equipment_id 等领域内容 ID
    /// - Quality           ：品质 ID；具体品质体系由业务层定义
    /// </summary>
    public readonly struct AffixSourceContext
    {
        public AffixSourceContext(string unitId, string unitType, string contentId, string quality)
        {
            UnitId = unitId ?? string.Empty;
            UnitType = unitType ?? string.Empty;
            ContentId = contentId ?? string.Empty;
            Quality = quality ?? string.Empty;
        }

        public string UnitId { get; }
        public string UnitType { get; }
        public string ContentId { get; }
        public string Quality { get; }

        public const string UnitTypeHero = "hero";
        public const string UnitTypeEnemy = "enemy";
    }
}
