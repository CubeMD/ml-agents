using System;
using System.Collections.Generic;

namespace mla
{
    public static class RewardProviderFactory
    {
        private static readonly Dictionary<RewardSignalType, Type> NameToClass = new Dictionary<RewardSignalType, Type>
        {
            { RewardSignalType.EXTRINSIC, typeof(ExtrinsicRewardProvider) },
            { RewardSignalType.CURIOSITY, typeof(CuriosityRewardProvider) },
            { RewardSignalType.GAIL, typeof(GAILRewardProvider) },
            { RewardSignalType.RND, typeof(RNDRewardProvider) }
        };

        public static BaseRewardProvider CreateRewardProvider(RewardSignalType name, BehaviorSpec specs, RewardSignalSettings settings)
        {
            if (!NameToClass.TryGetValue(name, out var rewardClass))
            {
                throw new Exception($"Unknown reward signal type {name}");
            }

            return (BaseRewardProvider)Activator.CreateInstance(rewardClass, specs, settings);
        }
    }

// Dummy enum
    public enum RewardSignalType
    {
        EXTRINSIC,
        CURIOSITY,
        GAIL,
        RND
    }
}