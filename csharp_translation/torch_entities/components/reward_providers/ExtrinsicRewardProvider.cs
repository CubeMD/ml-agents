using System;
using System.Collections.Generic;

namespace mla
{
    public class ExtrinsicRewardProvider : BaseRewardProvider
    {
        public bool AddGroupmateRewards { get; set; }

        public ExtrinsicRewardProvider(BehaviorSpec specs, RewardSignalSettings settings)
            : base(specs, settings)
        {
            AddGroupmateRewards = false;
        }

        public override Array Evaluate(AgentBuffer miniBatch)
        {
            throw new NotImplementedException();
        }

        public override Dictionary<string, Array> Update(AgentBuffer miniBatch)
        {
            return new Dictionary<string, Array>();
        }
    }
}
