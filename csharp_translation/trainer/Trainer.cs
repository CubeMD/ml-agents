using System;
using System.Collections.Generic;

namespace mla
{
    // using MLAgents.Trainers.Stats;
// using MLAgents.Trainers.Policy;
// using MLAgents.Trainers.Settings;
// using MLAgents.Envs;

    /// <summary>
    /// A helper class for a fixed-size queue.
    /// </summary>
    public class FixedSizeQueue<T> : Queue<T>
    {
        public int MaxSize { get; }

        public FixedSizeQueue(int maxSize)
        {
            MaxSize = maxSize;
        }

        public new void Enqueue(T item)
        {
            base.Enqueue(item);
            while (Count > MaxSize && MaxSize > 0)
            {
                Dequeue();
            }
        }
    }


    public abstract class Trainer
    {
        public string BrainName { get; }
        public TrainerSettings TrainerSettings { get; }
        private readonly bool _threaded;
        private readonly StatsReporter _statsReporter;
        public bool IsTraining { get; }
        public bool Load { get; }
        private readonly FixedSizeQueue<float> _rewardBuffer;
        public List<AgentManagerQueue<Policy>> PolicyQueues { get; } = new List<AgentManagerQueue<Policy>>();
        public List<AgentManagerQueue<Trajectory>> TrajectoryQueues { get; } = new List<AgentManagerQueue<Trajectory>>();
        protected int _step;
        public string ArtifactPath { get; }
        public int SummaryFreq { get; }
        public Dictionary<string, Policy> Policies { get; } = new Dictionary<string, Policy>();

        protected Trainer(
            string brainName,
            TrainerSettings trainerSettings,
            bool training,
            bool load,
            string artifactPath,
            int rewardBuffCap = 1)
        {
            BrainName = brainName;
            TrainerSettings = trainerSettings;
            _threaded = trainerSettings.Threaded;
            _statsReporter = new StatsReporter(brainName);
            IsTraining = training;
            Load = load;
            _rewardBuffer = new FixedSizeQueue<float>(rewardBuffCap);
            ArtifactPath = artifactPath;
            SummaryFreq = trainerSettings.SummaryFreq;
        }

        public StatsReporter StatsReporter => _statsReporter;

        public TrainerSettings Parameters => TrainerSettings;

        public int GetMaxSteps => TrainerSettings.MaxSteps;

        public int GetStep => _step;

        public bool Threaded => _threaded;

        public bool ShouldStillTrain => IsTraining && GetStep <= GetMaxSteps;

        public FixedSizeQueue<float> RewardBuffer => _rewardBuffer;

        public abstract void SaveModel();

        public abstract void EndEpisode();

        public abstract Policy CreatePolicy(BehaviorIdentifiers parsedBehaviorId, BehaviorSpec behaviorSpec);

        public abstract void AddPolicy(BehaviorIdentifiers parsedBehaviorId, Policy policy);

        public Policy GetPolicy(string nameBehaviorId)
        {
            return Policies[nameBehaviorId];
        }

        public abstract void Advance();

        public void PublishPolicyQueue(AgentManagerQueue<Policy> policyQueue)
        {
            PolicyQueues.Add(policyQueue);
        }

        public void SubscribeTrajectoryQueue(AgentManagerQueue<Trajectory> trajectoryQueue)
        {
            TrajectoryQueues.Add(trajectoryQueue);
        }

        public static string GetTrainerName()
        {
            throw new NotImplementedException();
        }
    }
}