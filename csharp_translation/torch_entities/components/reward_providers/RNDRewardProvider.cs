using System;
using System.Collections.Generic;

namespace mla
{
    public class RNDRewardProvider : BaseRewardProvider
    {
        private readonly RNDNetwork _randomNetwork;
        private readonly RNDNetwork _trainingNetwork;
        public object Optimizer; // torch.optim.Adam

        public RNDRewardProvider(BehaviorSpec specs, RNDSettings settings)
            : base(specs, settings)
        {
            throw new NotImplementedException();
        }

        public override Array Evaluate(AgentBuffer miniBatch)
        {
            throw new NotImplementedException();
        }

        public override Dictionary<string, Array> Update(AgentBuffer miniBatch)
        {
            throw new NotImplementedException();
        }

        public override Dictionary<string, NNModule> GetModules()
        {
            throw new NotImplementedException();
        }
    }

    public class RNDNetwork : NNModule
    {
        private const float EPSILON = 1e-10f;
        private readonly NetworkBody _encoder;

        public RNDNetwork(BehaviorSpec specs, RNDSettings settings)
        {
            throw new NotImplementedException();
        }

        public object Forward(AgentBuffer miniBatch) // torch.Tensor
        {
            throw new NotImplementedException();
        }
    }

// Dummy classes
    public class RNDSettings : RewardSignalSettings
    {
        public NetworkSettings network_settings;
        public float learning_rate;
    }
}