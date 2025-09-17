using System;
using System.Collections.Generic;
using System.Linq;

namespace mla
{
    // using MLAgents.Trainers.Policy;
// using MLAgents.Trainers.Optimizer;
// using MLAgents.Trainers.Settings;

    public abstract class OnPolicyTrainer : RlTrainer
    {
        protected OnPolicyHyperparamSettings Hyperparameters { get; }
        protected int Seed { get; }
        public Policy Policy { get; protected set; }
        public TorchOptimizer Optimizer { get; protected set; }

        protected OnPolicyTrainer(
            string behaviorName,
            int rewardBuffCap,
            TrainerSettings trainerSettings,
            bool training,
            bool load,
            int seed,
            string artifactPath)
            : base(behaviorName, trainerSettings, training, load, artifactPath, rewardBuffCap)
        {
            Hyperparameters = (OnPolicyHyperparamSettings)trainerSettings.Hyperparameters;
            Seed = seed;
        }

        public override bool IsReadyUpdate()
        {
            return UpdateBuffer.NumExperiences > Hyperparameters.BufferSize;
        }

        protected override bool UpdatePolicy()
        {
            int bufferLength = UpdateBuffer.NumExperiences;
            CumulativeReturnsSincePolicyUpdate.Clear();

            int batchSize = Hyperparameters.BatchSize - (Hyperparameters.BatchSize % Policy.SequenceLength);
            batchSize = Math.Max(batchSize, Policy.SequenceLength);

            int nSequences = Math.Max(1, Hyperparameters.BatchSize / Policy.SequenceLength);

            var advantages = UpdateBuffer[(int)BufferKey.ADVANTAGES]; // Assuming this is a flat array
            var mean = advantages.Average();
            var std = (float)Math.Sqrt(advantages.Select(x => (x - mean) * (x - mean)).Sum() / advantages.Count);
            var normalizedAdvantages = advantages.Select(x => (x - mean) / (std + 1e-10f)).ToArray();
            UpdateBuffer[(int)BufferKey.ADVANTAGES] = new List<float> { normalizedAdvantages.Length };


            var batchUpdateStats = new Dictionary<string, List<float>>();
            for (int i = 0; i < Hyperparameters.NumEpoch; i++)
            {
                UpdateBuffer.Shuffle(Policy.SequenceLength);
                var buffer = UpdateBuffer;
                int maxNumBatch = bufferLength / batchSize;
                for (int j = 0; j < maxNumBatch * batchSize; j += batchSize)
                {
                    var minibatch = buffer.MakeMiniBatch(j, j + batchSize);
                    var updateStats = Optimizer.Update(minibatch, nSequences);
                    // updateStats.Update(Optimizer.UpdateRewardSignals(minibatch)); // Assuming Update returns a dictionary
                    foreach (var stat in updateStats)
                    {
                        if (!batchUpdateStats.ContainsKey(stat.Key)) batchUpdateStats[stat.Key] = new List<float>();
                        batchUpdateStats[stat.Key].Add(stat.Value);
                    }
                }
            }

            foreach (var stat in batchUpdateStats)
            {
                StatsReporter.AddStat(stat.Key, stat.Value.Average());
            }

            if (Optimizer.BcModule != null)
            {
                var bcUpdateStats = Optimizer.BcModule.Update();
                foreach (var stat in bcUpdateStats)
                {
                    StatsReporter.AddStat(stat.Key, stat.Value);
                }
            }

            ClearUpdateBuffer();
            return true;
        }

        public override void AddPolicy(BehaviorIdentifiers parsedBehaviorId, Policy policy)
        {
            if (Policy != null)
            {
                Console.WriteLine($"Your environment contains multiple teams, but {this.GetType().Name} doesn't support adversarial games. Enable self-play to train adversarial games.");
            }
            Policy = policy;
            Policies[parsedBehaviorId.BehaviorId] = policy;

            Optimizer = (TorchOptimizer)CreateOptimizer();
            foreach (var rewardSignal in Optimizer.RewardSignals.Keys)
            {
                if (!CollectedRewards.ContainsKey(rewardSignal))
                {
                    CollectedRewards[rewardSignal] = new Dictionary<string, int>();
                }
            }

            ModelSaver.Register(Policy);
            ModelSaver.Register(Optimizer);
            ModelSaver.InitializeOrLoad();

            _step = policy.GetCurrentStep();
        }
    }
    public class OnPolicyHyperparamSettings
    {
        public int BufferSize;
        public int BatchSize;
        public int NumEpoch;
    }
    
    public class BcModule
    {
        public Dictionary<string, float> Update() => new Dictionary<string, float>();
    }


}