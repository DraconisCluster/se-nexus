using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

// Torch's patch API on top of Harmony, so the shared sync components patch the same way on both hosts.
// Both match patch parameters by name (including __instance and __result) and skip the original when a prefix
// returns false. Torch queues patches until a commit; here they are applied as they are added.
namespace Torch.Managers.PatchManager
{
    public sealed class PatchManager
    {
        internal static readonly Harmony Harmony = new Harmony("NexusGlobal");

        private readonly PatchContext context = new PatchContext();

        public PatchContext AcquireContext() => context;

        public MethodRewritePattern GetPattern(MethodBase method) => context.GetPattern(method);
    }

    public sealed class PatchContext
    {
        private readonly Dictionary<MethodBase, MethodRewritePattern> patterns = new Dictionary<MethodBase, MethodRewritePattern>();

        public MethodRewritePattern GetPattern(MethodBase method)
        {
            if (method == null)
                throw new ArgumentNullException(nameof(method), "The method to patch was not found. Was there a game update?");

            if (!patterns.TryGetValue(method, out MethodRewritePattern pattern))
                patterns.Add(method, pattern = new MethodRewritePattern(method));

            return pattern;
        }
    }

    public sealed class MethodRewritePattern
    {
        public MethodRewriteSet Prefixes { get; }
        public MethodRewriteSet Suffixes { get; }

        internal MethodRewritePattern(MethodBase target)
        {
            Prefixes = new MethodRewriteSet(patch => PatchManager.Harmony.Patch(target, prefix: new HarmonyMethod(patch)));
            Suffixes = new MethodRewriteSet(patch => PatchManager.Harmony.Patch(target, postfix: new HarmonyMethod(patch)));
        }
    }

    public sealed class MethodRewriteSet
    {
        private readonly HashSet<MethodInfo> patches = new HashSet<MethodInfo>();
        private readonly Action<MethodInfo> apply;

        internal MethodRewriteSet(Action<MethodInfo> apply)
        {
            this.apply = apply;
        }

        /// <summary>Applies the patch. Returns false if it was already added.</summary>
        public bool Add(MethodInfo patch)
        {
            if (patch == null)
                throw new ArgumentNullException(nameof(patch));

            if (!patches.Add(patch))
                return false;

            apply(patch);
            return true;
        }
    }
}
