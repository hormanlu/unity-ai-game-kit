using System;

namespace AI.GameplayAbility
{
    public enum ModifierOp
    {
        /// <summary>+X 加值（整数）</summary>
        Add = 0,
        /// <summary>×（100+X）/100 百分比（整数 percent）</summary>
        MultiplyPercent = 1,
        /// <summary>覆盖为 X</summary>
        Override = 2
    }

    /// <summary>
    /// 单个属性修饰。GE 把一组 Modifier 应用到目标 AttributeSet。
    /// MagnitudeValue 整数化（不允许浮点）。
    /// </summary>
    [Serializable]
    public struct Modifier
    {
        public AttributeId Target;
        public ModifierOp Op;
        public int MagnitudeValue;

        public Modifier(AttributeId target, ModifierOp op, int magnitudeValue)
        {
            Target = target;
            Op = op;
            MagnitudeValue = magnitudeValue;
        }

        public override string ToString() => $"{Target} {Op} {MagnitudeValue}";
    }
}
