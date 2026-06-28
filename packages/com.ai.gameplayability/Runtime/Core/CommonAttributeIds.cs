namespace AI.GameplayAbility
{
    /// <summary>
    /// 公共属性 ID。配表落地时与 attribute_def_table 对齐。
    /// 这里硬编码核心属性，避免运行时第一次创建 AttributeSet 时还要先注册。
    /// </summary>
    public static class CommonAttributeIds
    {
        public static readonly AttributeId Hp = new AttributeId(1);
        public static readonly AttributeId HpMax = new AttributeId(2);
        public static readonly AttributeId Atk = new AttributeId(3);
        public static readonly AttributeId Initiative = new AttributeId(4);
        public static readonly AttributeId UltimateCharge = new AttributeId(5);
        public static readonly AttributeId UltimateChargeMax = new AttributeId(6);
        public static readonly AttributeId PierceCount = new AttributeId(7);
        public static readonly AttributeId PierceFalloff = new AttributeId(8);
        public static readonly AttributeId Rank = new AttributeId(9);
        public static readonly AttributeId Accuracy = new AttributeId(10);     // 命中率，百分制整数 (默认 100)
        public static readonly AttributeId Evasion = new AttributeId(11);      // 闪避率，百分制整数 (默认 0)
        public static readonly AttributeId CritRate = new AttributeId(12);     // 暴击率，百分制整数 (默认 0)
        public static readonly AttributeId CritDamage = new AttributeId(13);   // 暴击倍率，百分制整数 (默认 150 = 1.50×)
        public static readonly AttributeId Defense = new AttributeId(14);      // 防御，按公式减伤 (默认 0)
        public static readonly AttributeId BreakHp = new AttributeId(15);      // 障碍破坏值，战斗内同样由 GAS 统一托管
        public static readonly AttributeId GuanzhenRange = new AttributeId(16); // 贯阵枪锋扫描距离
        public static readonly AttributeId GuanzhenTargetCount = new AttributeId(17); // 贯阵最多命中目标数
        public static readonly AttributeId GuanzhenDamage = new AttributeId(18); // 贯阵单目标伤害
        public static readonly AttributeId MoveRange = new AttributeId(19); // 单次主动移动距离
        public static readonly AttributeId AttackRange = new AttributeId(20); // 普通攻击距离
        public static readonly AttributeId Armor = new AttributeId(21); // 护甲，先于生命承受伤害
    }
}
