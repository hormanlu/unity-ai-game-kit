using System.Collections.Generic;
using NUnit.Framework;
using AI.Affix;

namespace AI.Affix.Tests
{
    /// <summary>
    /// AffixBuffMutator 行为验证：叠层、反向词缀互转、时长合并。
    /// 详见 Docs/Technical/Framework/AffixSystem.md §11+。
    /// </summary>
    public class AffixBuffMutatorTests
    {
        private static AffixDef NewAffix(string id, int rankCap = 3, bool isPositive = true, string reverseId = null)
        {
            return new AffixDef
            {
                AffixId = id,
                Name = id,
                Scope = AffixScope.Battle,
                Category = AffixCategory.Offense,
                Kind = AffixKind.Modifier,
                State = AffixState.Normal,
                AffixRank = 1,
                RankCap = rankCap,
                Weight = 1,
                IsPositive = isPositive,
                ReverseAffixId = reverseId,
                Effects = new List<AffixEffect>()
            };
        }

        [Test]
        public void ApplyStack_SameId_StacksUpToCap()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("burn", rankCap: 2));
            AffixBuffMutator mut = new AffixBuffMutator(reg);

            List<AffixStackEntry> stacks = mut.ApplyStack(null, "burn"); // [burn x1]
            stacks = mut.ApplyStack(stacks, "burn");                     // [burn x2]
            stacks = mut.ApplyStack(stacks, "burn");                     // 仍然 x2（cap）

            Assert.AreEqual(1, stacks.Count);
            Assert.AreEqual("burn", stacks[0].AffixId);
            Assert.AreEqual(2, stacks[0].Stacks);
        }

        [Test]
        public void ApplyStack_ReverseAffix_CancelsBoth()
        {
            // attack_up 与 attack_down 互为反向。
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("attack_up", isPositive: true, reverseId: "attack_down"));
            reg.Register(NewAffix("attack_down", isPositive: false, reverseId: "attack_up"));
            AffixBuffMutator mut = new AffixBuffMutator(reg);

            // 先叠 2 层 attack_up
            List<AffixStackEntry> stacks = mut.ApplyStack(null, "attack_up");
            stacks = mut.ApplyStack(stacks, "attack_up");
            Assert.AreEqual(2, stacks[0].Stacks);

            // 再加 1 个 attack_down → 触发互抵：attack_up -1 = 1
            stacks = mut.ApplyStack(stacks, "attack_down");
            Assert.AreEqual(1, stacks.Count);
            Assert.AreEqual("attack_up", stacks[0].AffixId);
            Assert.AreEqual(1, stacks[0].Stacks);

            // 再加 1 个 attack_down → 又互抵：attack_up -1 = 0 → 移除
            stacks = mut.ApplyStack(stacks, "attack_down");
            Assert.AreEqual(0, stacks.Count);
        }

        [Test]
        public void ApplyStack_NewAffix_AppendsEntry()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("haste"));
            reg.Register(NewAffix("shield"));
            AffixBuffMutator mut = new AffixBuffMutator(reg);

            List<AffixStackEntry> stacks = mut.ApplyStack(null, "haste");
            stacks = mut.ApplyStack(stacks, "shield");

            Assert.AreEqual(2, stacks.Count);
        }

        [Test]
        public void ApplyStack_RegistryMissing_Throws()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            AffixBuffMutator mut = new AffixBuffMutator(reg);

            Assert.Throws<System.InvalidOperationException>(() => mut.ApplyStack(null, "unknown_affix"));
        }

        [Test]
        public void MergeDuration_Max_TakesLargerDuration()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("poison"));
            AffixBuffMutator mut = new AffixBuffMutator(reg);
            List<AffixStackEntry> stacks = new List<AffixStackEntry>
            {
                new AffixStackEntry { AffixId = "poison", Stacks = 1, DurationTurns = 3, IsPositive = false }
            };

            stacks = mut.MergeDuration(stacks, "poison", 2, DurationMergeMode.Max);
            Assert.AreEqual(3, stacks[0].DurationTurns); // 不缩短

            stacks = mut.MergeDuration(stacks, "poison", 5, DurationMergeMode.Max);
            Assert.AreEqual(5, stacks[0].DurationTurns); // 取大
        }

        [Test]
        public void MergeDuration_Sum_AddsDuration()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("poison"));
            AffixBuffMutator mut = new AffixBuffMutator(reg);
            List<AffixStackEntry> stacks = new List<AffixStackEntry>
            {
                new AffixStackEntry { AffixId = "poison", Stacks = 1, DurationTurns = 3, IsPositive = false }
            };

            stacks = mut.MergeDuration(stacks, "poison", 4, DurationMergeMode.Sum);
            Assert.AreEqual(7, stacks[0].DurationTurns);
        }

        [Test]
        public void MergeDuration_Refresh_OverwritesDuration()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("poison"));
            AffixBuffMutator mut = new AffixBuffMutator(reg);
            List<AffixStackEntry> stacks = new List<AffixStackEntry>
            {
                new AffixStackEntry { AffixId = "poison", Stacks = 1, DurationTurns = 5, IsPositive = false }
            };

            stacks = mut.MergeDuration(stacks, "poison", 2, DurationMergeMode.Refresh);
            Assert.AreEqual(2, stacks[0].DurationTurns);
        }

        [Test]
        public void MergeDuration_NotFound_Throws()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("unknown"));
            AffixBuffMutator mut = new AffixBuffMutator(reg);
            List<AffixStackEntry> input = new List<AffixStackEntry>
            {
                new AffixStackEntry { AffixId = "a", Stacks = 1, DurationTurns = 3 }
            };
            Assert.Throws<System.InvalidOperationException>(() => mut.MergeDuration(input, "unknown", 5, DurationMergeMode.Max));
        }

        [Test]
        public void Reverse_Configured_ReturnsId()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("attack_up", reverseId: "attack_down"));
            AffixBuffMutator mut = new AffixBuffMutator(reg);
            Assert.AreEqual("attack_down", mut.Reverse("attack_up"));
        }

        [Test]
        public void Reverse_NotConfigured_ReturnsNull()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("plain"));
            AffixBuffMutator mut = new AffixBuffMutator(reg);
            Assert.IsNull(mut.Reverse("plain"));
            Assert.Throws<System.InvalidOperationException>(() => mut.Reverse("not_registered"));
        }
    }
}
