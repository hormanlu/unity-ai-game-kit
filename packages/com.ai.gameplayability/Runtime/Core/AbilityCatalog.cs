using System.Collections.Generic;

namespace AI.GameplayAbility
{
    /// <summary>
    /// Ability 字符串 ID → GameplayAbility 实例 / 工厂的注册表。
    ///
    /// 设计：
    /// - Battle Core 的 BattleUnitState.GasAbilityIds 是 string 列表（如 "ability.zhao_yun.dash"）。
    /// - GAS 内部所有 API 用 AbilityId（int 整数）。两边需要一座映射桥。
    /// - 这个 Catalog 就是桥：从 string 路径取一份**新建** GameplayAbility 实例（每个 caster 独立挂）。
    /// - 注册端可以是 ScriptableObject 配表 / 代码静态注册 / Demo 直接 Register。
    ///
    /// 重放友好：同样的 string → 同样的 AbilityId。AbilityId 由配表保证全局唯一。
    /// </summary>
    public sealed class AbilityCatalog
    {
        private readonly Dictionary<string, AbilityCatalogEntry> m_byPath
            = new Dictionary<string, AbilityCatalogEntry>(System.StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, string> m_byId = new Dictionary<int, string>();

        /// <summary>
        /// 注册一个 Ability：string 路径 → 整数 AbilityId + 工厂方法。
        /// 工厂每次返回一个**新实例**，避免多个 Caster 共享同一 GameplayAbility 状态。
        /// </summary>
        public void Register(string path, AbilityId id, System.Func<GameplayAbility> factory)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (factory == null) return;
            m_byPath[path] = new AbilityCatalogEntry(id, factory);
            m_byId[id.Id] = path;
        }

        public bool TryGetId(string path, out AbilityId id)
        {
            if (!string.IsNullOrEmpty(path) && m_byPath.TryGetValue(path, out AbilityCatalogEntry entry))
            {
                id = entry.Id;
                return true;
            }
            id = default;
            return false;
        }

        public bool TryGetPath(AbilityId id, out string path)
        {
            return m_byId.TryGetValue(id.Id, out path);
        }

        /// <summary>
        /// 实例化指定路径的 Ability。失败返回 null。
        /// </summary>
        public GameplayAbility Create(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            return m_byPath.TryGetValue(path, out AbilityCatalogEntry entry) ? entry.Factory() : null;
        }

        /// <summary>
        /// 把 Ability 路径列表批量挂到 system。已存在的（同 AbilityId）跳过。
        /// 返回成功挂载数。
        /// </summary>
        public int GrantAll(AbilitySystem system, IReadOnlyList<string> paths)
        {
            if (system == null || paths == null) return 0;
            int granted = 0;
            for (int i = 0; i < paths.Count; i++)
            {
                GameplayAbility ability = Create(paths[i]);
                if (ability == null) continue;
                if (system.FindAbility(ability.Id) != null) continue;
                system.GrantAbility(ability);
                granted++;
            }
            return granted;
        }

        public int Count => m_byPath.Count;

        private readonly struct AbilityCatalogEntry
        {
            public readonly AbilityId Id;
            public readonly System.Func<GameplayAbility> Factory;
            public AbilityCatalogEntry(AbilityId id, System.Func<GameplayAbility> factory)
            {
                Id = id;
                Factory = factory;
            }
        }
    }
}
