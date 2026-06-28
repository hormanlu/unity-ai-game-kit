using System;
using System.Collections.Generic;

namespace AI.Affix
{
    /// <summary>
    /// 词缀掉落品质策略。
    /// 给定 (level, seed)，按"绿/蓝/紫/橙基础权重 + 等级偏移 + 保底 + 硬防呆"的顺序决定本次掉落品质。
    /// 决定性：仅依赖整数 RNG，不依赖 UnityEngine.Random / System.Random。
    ///
    /// 策略口径：
    /// - 基础权重：Green=600 / Blue=300 / Purple=80 / Orange=20（整数权重，permyriad 风格）。
    /// - 等级偏移：每 LevelStep 级，把权重从低品质向高品质平移 LevelShiftPerStep（permyriad）。
    ///   level &lt;= 0 不偏移。
    /// - 保底：每 PityWindow 次抽样里，至少要出现 1 次"高于 PityFloor"的品质；
    ///   如果窗口里都没出现，则下次强制抽 PityFloor+1 及以上（按当前权重选最高可命中）。
    /// - 硬防呆：所有权重总和 &lt;= 0 时回退 Common。Quality 越界回退 Green。
    /// </summary>
    public sealed class AffixDropPolicy
    {
        // 基础权重（permyriad 风格的整数）
        public int WeightCommon = 0;
        public int WeightGreen = 600;
        public int WeightBlue = 300;
        public int WeightPurple = 80;
        public int WeightOrange = 20;

        // 等级偏移：每 LevelStep 等级把 LevelShiftPerStep 从下方品质流到上方品质。
        public int LevelStep = 5;
        public int LevelShiftPerStep = 10;

        // 保底窗口：PityWindow 次抽样内至少出现一次 > PityFloor 的品质。
        public int PityWindow = 10;
        public AffixQuality PityFloor = AffixQuality.Green;

        public AffixDropPolicy() { }

        /// <summary>
        /// 单次掉落抽样。state 用于跨调用维护保底计数；首次传入 <see cref="AffixDropState.New"/>。
        /// </summary>
        public AffixQuality RollQuality(int level, int seed, ref AffixDropState state)
        {
            int[] weights = ComputeWeights(level);
            ApplyPity(state, weights);

            long total = 0;
            for (int i = 0; i < weights.Length; i++) total += Math.Max(0, weights[i]);
            if (total <= 0)
            {
                // 硬防呆：权重塌方时回退 Common。
                state.Step(AffixQuality.Common, PityFloor, PityWindow);
                return AffixQuality.Common;
            }

            uint rng = unchecked((uint)seed) + 0x9E3779B9u;
            rng = NextRandom(rng);
            long pick = (long)(rng % (ulong)total);
            long acc = 0;
            AffixQuality picked = AffixQuality.Green; // 防呆默认值
            for (int i = 0; i < weights.Length; i++)
            {
                acc += Math.Max(0, weights[i]);
                if (pick < acc)
                {
                    picked = (AffixQuality)i;
                    break;
                }
            }

            state.Step(picked, PityFloor, PityWindow);
            return picked;
        }

        public int[] ComputeWeights(int level)
        {
            int[] w = new int[5];
            w[(int)AffixQuality.Common] = Math.Max(0, WeightCommon);
            w[(int)AffixQuality.Green] = Math.Max(0, WeightGreen);
            w[(int)AffixQuality.Blue] = Math.Max(0, WeightBlue);
            w[(int)AffixQuality.Purple] = Math.Max(0, WeightPurple);
            w[(int)AffixQuality.Orange] = Math.Max(0, WeightOrange);

            if (level <= 0 || LevelStep <= 0 || LevelShiftPerStep <= 0) return w;

            int steps = level / LevelStep;
            if (steps <= 0) return w;
            int shift = steps * LevelShiftPerStep;

            // 把"下"流到"上"：Common→Green→Blue→Purple→Orange，每对相邻最多 shift。
            for (int i = 0; i < w.Length - 1; i++)
            {
                int delta = Math.Min(shift, w[i]);
                w[i] -= delta;
                w[i + 1] += delta;
            }
            return w;
        }

        private void ApplyPity(AffixDropState state, int[] weights)
        {
            if (PityWindow <= 0) return;
            if (state.RollsSinceFloor + 1 < PityWindow) return;

            // 窗口内仍未出现 > PityFloor，把 PityFloor 及以下的权重清零，强制选高品质。
            int floorIdx = (int)PityFloor;
            for (int i = 0; i <= floorIdx && i < weights.Length; i++) weights[i] = 0;
        }

        private static uint NextRandom(uint state)
        {
            unchecked
            {
                state += 0x9E3779B9u;
                uint z = state;
                z = (z ^ (z >> 16)) * 0x85EBCA6Bu;
                z = (z ^ (z >> 13)) * 0xC2B2AE35u;
                z = z ^ (z >> 16);
                return z;
            }
        }
    }

    /// <summary>
    /// AffixDropPolicy 的跨调用状态。调用方按"某个掉落上下文（玩家/装备槽/事件）"持有一份。
    /// 字段保持 mutable，通过 <see cref="Step"/> 更新。
    /// </summary>
    public struct AffixDropState
    {
        public int RollsSinceFloor;
        public AffixQuality LastQuality;

        public static AffixDropState New => new AffixDropState { RollsSinceFloor = 0, LastQuality = AffixQuality.Common };

        public void Step(AffixQuality picked, AffixQuality pityFloor, int pityWindow)
        {
            LastQuality = picked;
            if ((int)picked > (int)pityFloor)
            {
                RollsSinceFloor = 0;
            }
            else
            {
                if (pityWindow <= 0)
                {
                    RollsSinceFloor = 0;
                }
                else
                {
                    RollsSinceFloor = Math.Min(RollsSinceFloor + 1, pityWindow);
                }
            }
        }
    }
}
