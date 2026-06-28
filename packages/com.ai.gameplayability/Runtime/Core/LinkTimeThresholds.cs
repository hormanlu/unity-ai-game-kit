namespace AI.GameplayAbility
{
    /// <summary>
    /// 林克时间四档分级。表现层据此决定凝滞时长 / 镜头 / 是否暂停输入。
    /// 与 Docs/Design/Systems/心流与打击感.md §2 对齐。
    /// </summary>
    public enum LinkTimeLevel
    {
        L0 = 0, // 无打断
        L1 = 1, // 短停顿
        L2 = 2, // 中停顿（仪式感）
        L3 = 3, // 长停顿（演出，输入暂停）
    }

    /// <summary>
    /// 林克时间触发阈值与时长上限。
    ///
    /// 当前是「集中静态常量」实现：
    /// - 优点：零开销，整数确定性，重放友好。
    /// - 缺点：策划改值需重编。
    ///
    /// 后续若需要按关卡 / 难度调，会平滑切换为 ScriptableObject 配表，
    /// 但调用方接口（GetChainThreshold / GetDurationMs / TotalBudgetMs）保持不变。
    ///
    /// 与 Docs/Design/Systems/心流与打击感.md §2、§11 阈值表对齐，
    /// 改这里的常量必须同步更新文档。
    /// </summary>
    public static class LinkTimeThresholds
    {
        // ---- 合成连击 chain 长度触发阈值 ----
        public const int ChainThresholdL1 = 3;
        public const int ChainThresholdL2 = 5;
        public const int ChainThresholdL3 = 8;

        // ---- 各档凝滞时长（毫秒）：[Min, Max] 区间，由 chain 长度线性插值 ----
        public const int DurationMsL1Min = 250;
        public const int DurationMsL1Max = 400;
        public const int DurationMsL2Min = 600;
        public const int DurationMsL2Max = 900;
        public const int DurationMsL3Min = 1200;
        public const int DurationMsL3Max = 2000;

        // ---- 单局林克时间总预算（毫秒），KPI link_time_total_ms 对照 ----
        public const int TotalBudgetMs = 8000;

        // ---- 同回合单一 Cue 触发上限（防无限拖）：每多一次 chain 增加 100ms，硬上限 1500ms ----
        public const int SameTurnDurationStepMs = 100;
        public const int SameTurnDurationCapMs = 1500;

        /// <summary>
        /// 给定连击长度，返回该次合成应触发的林克时间等级。
        /// 长度低于 L1 阈值返回 L0（不打断）。
        /// </summary>
        public static LinkTimeLevel ResolveLevelByChain(int chainLength)
        {
            if (chainLength >= ChainThresholdL3) return LinkTimeLevel.L3;
            if (chainLength >= ChainThresholdL2) return LinkTimeLevel.L2;
            if (chainLength >= ChainThresholdL1) return LinkTimeLevel.L1;
            return LinkTimeLevel.L0;
        }

        /// <summary>
        /// 取某档对应的 chain 阈值。L0 视为不要求 chain，返回 0；非法档返回 int.MaxValue。
        /// </summary>
        public static int GetChainThreshold(LinkTimeLevel level)
        {
            switch (level)
            {
                case LinkTimeLevel.L0: return 0;
                case LinkTimeLevel.L1: return ChainThresholdL1;
                case LinkTimeLevel.L2: return ChainThresholdL2;
                case LinkTimeLevel.L3: return ChainThresholdL3;
                default: return int.MaxValue;
            }
        }

        /// <summary>
        /// 给定档位，返回 [Min, Max] 时长区间。L0 返回 (0, 0)。
        /// </summary>
        public static void GetDurationMsRange(LinkTimeLevel level, out int minMs, out int maxMs)
        {
            switch (level)
            {
                case LinkTimeLevel.L1: minMs = DurationMsL1Min; maxMs = DurationMsL1Max; return;
                case LinkTimeLevel.L2: minMs = DurationMsL2Min; maxMs = DurationMsL2Max; return;
                case LinkTimeLevel.L3: minMs = DurationMsL3Min; maxMs = DurationMsL3Max; return;
                default: minMs = 0; maxMs = 0; return;
            }
        }
    }
}
