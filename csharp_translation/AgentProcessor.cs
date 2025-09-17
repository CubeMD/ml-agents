using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace mla
{
    // using MLAgents.Trainers.Policy;
// using MLAgents.Trainers.Stats;
// using MLAgents.TorchUtils; // Placeholder

    public class AgentProcessor
    {
        protected readonly Dictionary<GlobalAgentId, List<AgentExperience>> _experienceBuffers = new Dictionary<GlobalAgentId, List<AgentExperience>>();
        private readonly Dictionary<GlobalAgentId, (DecisionStep, int)> _lastStepResult = new Dictionary<GlobalAgentId, (DecisionStep, int)>();
        private readonly Dictionary<GlobalGroupId, Dictionary<GlobalAgentId, List<float[]>>> _currentGroupObs = new Dictionary<GlobalGroupId, Dictionary<GlobalAgentId, List<float[]>>>();
        private readonly Dictionary<GlobalGroupId, Dictionary<GlobalAgentId, AgentStatus>> _groupStatus = new Dictionary<GlobalGroupId, Dictionary<GlobalAgentId, AgentStatus>>();
        private readonly Dictionary<GlobalAgentId, ActionInfoOutputs> _lastTakeActionOutputs = new Dictionary<GlobalAgentId, ActionInfoOutputs>();

        private readonly Dictionary<GlobalAgentId, int> _episodeSteps = new Dictionary<GlobalAgentId, int>();
        private readonly Dictionary<GlobalAgentId, float> _episodeRewards = new Dictionary<GlobalAgentId, float>();
        protected readonly StatsReporter _statsReporter;
        private readonly int _maxTrajectoryLength;
        private readonly List<AgentManagerQueue<Trajectory>> _trajectoryQueues = new List<AgentManagerQueue<Trajectory>>();
        protected readonly string _behaviorId;

        public Policy policy;

        public AgentProcessor(
            Policy policy,
            string behaviorId,
            StatsReporter statsReporter,
            int maxTrajectoryLength)
        {
            this.policy = policy;
            _behaviorId = behaviorId;
            _statsReporter = statsReporter;
            _maxTrajectoryLength = maxTrajectoryLength;
        }

        public void AddExperiences(
            DecisionSteps decisionSteps,
            TerminalSteps terminalSteps,
            int workerId,
            ActionInfo previousAction)
        {
            var takeActionOutputs = previousAction.Outputs;
            if (takeActionOutputs.ContainsKey("entropy"))
            {
                var entropy = (float)takeActionOutputs["entropy"]; // Assuming conversion
                _statsReporter.AddStat("Policy/Entropy", entropy);
            }

            var actionGlobalAgentIds = previousAction.AgentIds.Select(id => get_global_agent_id(workerId, id)).ToList();
            foreach (var globalId in actionGlobalAgentIds)
            {
                if (_lastStepResult.ContainsKey(globalId))
                {
                    _lastTakeActionOutputs[globalId] = (ActionInfoOutputs)takeActionOutputs;
                }
            }

            foreach (var terminalStep in terminalSteps.Values)
            {
                AddGroupStatusAndObs(terminalStep.Value, workerId);
            }
            foreach (var terminalStep in terminalSteps.Values)
            {
                var localId = terminalStep.Value.AgentId;
                ProcessStep(terminalStep.Value, workerId, terminalSteps.AgentIdToIndex[localId]);
            }

            foreach (var ongoingStep in decisionSteps.Values)
            {
                AddGroupStatusAndObs(ongoingStep.Value, workerId);
            }
            foreach (var ongoingStep in decisionSteps.Values)
            {
                var localId = ongoingStep.Value.AgentId;
                ProcessStep(ongoingStep.Value, workerId, decisionSteps.AgentIdToIndex[localId]);
            }

            foreach (var terminalStep in terminalSteps.Values)
            {
                var localId = terminalStep.Value.AgentId;
                var globalId = get_global_agent_id(workerId, localId);
                ClearGroupStatusAndObs(globalId);
            }

            foreach (var gid in actionGlobalAgentIds)
            {
                if (_lastStepResult.ContainsKey(gid) && takeActionOutputs.ContainsKey("action"))
                {
                    policy.SavePreviousAction(new[] { gid }, (float[])takeActionOutputs["action"]);
                }
            }
        }

        private void AddGroupStatusAndObs(IStep step, int workerId)
        {
            var globalAgentId = get_global_agent_id(workerId, step.AgentId);
            if (_lastStepResult.TryGetValue(globalAgentId, out var storedResult) &&
                _lastTakeActionOutputs.TryGetValue(globalAgentId, out var storedActionOutputs))
            {
                var (storedDecisionStep, idx) = storedResult;
                if (step.GroupId > 0)
                {
                    var globalGroupId = get_global_group_id(workerId, step.GroupId);
                    var storedActions = (ActionTuple)storedActionOutputs["action"];
                    var actionTuple = new ActionTuple
                    {
                        Continuous = new[] { storedActions.Continuous[idx] },
                        Discrete = new[] { storedActions.Discrete[idx] }
                    };
                    var groupStatus = new AgentStatus
                    {
                        Obs = storedDecisionStep.Obs,
                        Reward = step.Reward,
                        Action = actionTuple,
                        Done = step is TerminalStep
                    };

                    if (!_groupStatus.ContainsKey(globalGroupId)) _groupStatus[globalGroupId] = new Dictionary<GlobalAgentId, AgentStatus>();
                    _groupStatus[globalGroupId][globalAgentId] = groupStatus;

                    if (!_currentGroupObs.ContainsKey(globalGroupId)) _currentGroupObs[globalGroupId] = new Dictionary<GlobalAgentId, List<float[]>>();
                    _currentGroupObs[globalGroupId][globalAgentId] = step.Obs;
                }
            }
        }

        private void ClearGroupStatusAndObs(GlobalAgentId globalId)
        {
            DeleteInNestedDict(_currentGroupObs, globalId);
            DeleteInNestedDict(_groupStatus, globalId);
        }

        private void DeleteInNestedDict<TValue>(Dictionary<GlobalGroupId, Dictionary<GlobalAgentId, TValue>> nestedDict, GlobalAgentId key)
        {
            var keys = new List<GlobalGroupId>(nestedDict.Keys);
            foreach (var managerId in keys)
            {
                var teamGroup = nestedDict[managerId];
                teamGroup.Remove(key);
                if (teamGroup.Count == 0)
                {
                    nestedDict.Remove(managerId);
                }
            }
        }

        private void ProcessStep(IStep step, int workerId, int index)
        {
            bool terminated = step is TerminalStep;
            var globalAgentId = get_global_agent_id(workerId, step.AgentId);
            var globalGroupId = get_global_group_id(workerId, step.GroupId);

            if (_lastStepResult.TryGetValue(globalAgentId, out var storedResult) &&
                _lastTakeActionOutputs.TryGetValue(globalAgentId, out var storedActionOutputs))
            {
                var (storedDecisionStep, idx) = storedResult;

                if (!terminated)
                {
                    _lastStepResult[globalAgentId] = ((DecisionStep)step, index);
                }
                else
                {
                    _lastStepResult.Remove(globalAgentId);
                }


                var obs = storedDecisionStep.Obs;
                float[] memory = policy.UseRecurrent ? policy.RetrievePreviousMemories(new[] { globalAgentId })[0] : null;
                bool interrupted = terminated ? ((TerminalStep)step).Interrupted : false;
                var storedActions = (ActionTuple)storedActionOutputs["action"];
                var actionTuple = new ActionTuple
                {
                    Continuous = new[] { storedActions.Continuous[idx] },
                    Discrete = new[] { storedActions.Discrete[idx] }
                };
                var logProbsTuple = (LogProbsTuple)(storedActionOutputs.ContainsKey("log_probs") ? storedActionOutputs["log_probs"] : LogProbsTuple.EmptyLogProbs());
                var actionMask = storedDecisionStep.ActionMask;
                var prevAction = policy.RetrievePreviousAction(new[] { globalAgentId })[0];
                var groupStatuses = new List<AgentStatus>();
                if (_groupStatus.ContainsKey(globalGroupId))
                {
                    groupStatuses.AddRange(
                        _groupStatus[globalGroupId]
                            .Where(kvp => kvp.Key.agentId != globalAgentId.agentId)
                            .Select(kvp => kvp.Value)
                    );
                }


                var experience = new AgentExperience
                {
                    Obs = obs,
                    Reward = step.Reward,
                    Done = terminated,
                    Action = actionTuple,
                    ActionProbs = logProbsTuple,
                    ActionMask = actionMask,
                    PrevAction = prevAction,
                    Interrupted = interrupted,
                    Memory = memory,
                    GroupStatus = groupStatuses,
                    GroupReward = step.GroupReward,
                };

                if (!_experienceBuffers.ContainsKey(globalAgentId)) _experienceBuffers[globalAgentId] = new List<AgentExperience>();
                _experienceBuffers[globalAgentId].Add(experience);
                if (!_episodeRewards.ContainsKey(globalAgentId)) _episodeRewards[globalAgentId] = 0;
                _episodeRewards[globalAgentId] += step.Reward;

                if (!terminated)
                {
                    if (!_episodeSteps.ContainsKey(globalAgentId)) _episodeSteps[globalAgentId] = 0;
                    _episodeSteps[globalAgentId] += 1;
                }

                if (_experienceBuffers[globalAgentId].Count >= _maxTrajectoryLength || terminated)
                {
                    var nextObs = step.Obs;
                    var nextGroupObs = new List<List<float[]>>();
                    if (_currentGroupObs.ContainsKey(globalGroupId))
                    {
                        nextGroupObs.AddRange(
                            _currentGroupObs[globalGroupId]
                                .Where(kvp => kvp.Key.agentId != globalAgentId.agentId)
                                .Select(kvp => kvp.Value)
                        );
                    }

                    var trajectory = new Trajectory(
                        steps: _experienceBuffers[globalAgentId],
                        agentId: globalAgentId.agentId.ToString(),
                        nextObs: nextObs,
                        nextGroupObs: nextGroupObs,
                        behaviorId: _behaviorId
                    );
                    foreach (var trajQueue in _trajectoryQueues)
                    {
                        trajQueue.Put(trajectory);
                    }
                    _experienceBuffers[globalAgentId].Clear();
                }

                if (terminated)
                {
                    _statsReporter.AddStat("Environment/Episode Length", _episodeSteps.ContainsKey(globalAgentId) ? _episodeSteps[globalAgentId] : 0);
                    CleanAgentData(globalAgentId);
                }
            }
            else if (!terminated)
            {
                _lastStepResult[globalAgentId] = ((DecisionStep)step, index);
            }
        }

        private void CleanAgentData(GlobalAgentId globalId)
        {
            _experienceBuffers.Remove(globalId);
            _lastTakeActionOutputs.Remove(globalId);
            _lastStepResult.Remove(globalId);
            _episodeSteps.Remove(globalId);
            _episodeRewards.Remove(globalId);
            policy.RemovePreviousAction(new[] { globalId });
            policy.RemoveMemories(new[] { globalId });
        }

        public void PublishTrajectoryQueue(AgentManagerQueue<Trajectory> trajectoryQueue)
        {
            _trajectoryQueues.Add(trajectoryQueue);
        }

        public void EndEpisode()
        {
            var allGids = new List<GlobalAgentId>(_experienceBuffers.Keys);
            foreach (var gid in allGids)
            {
                CleanAgentData(gid);
            }
        }

        // Dummy helper methods to allow compilation
        private GlobalAgentId get_global_agent_id(int worker, int agent) => new GlobalAgentId { workerId = worker, agentId = agent };
        private GlobalGroupId get_global_group_id(int worker, int group) => new GlobalGroupId { workerId = worker, groupId = group };

    }

    public class AgentManagerQueue<T>
    {
        public class EmptyException : Exception
        {
            public EmptyException(string message) : base(message) { }
        }

        private readonly BlockingCollection<T> _queue;
        public string BehaviorId { get; }
        public int MaxLen { get; }

        public AgentManagerQueue(string behaviorId, int maxlen = 0)
        {
            BehaviorId = behaviorId;
            MaxLen = maxlen;
            if (maxlen > 0)
            {
                _queue = new BlockingCollection<T>(maxlen);
            }
            else
            {
                _queue = new BlockingCollection<T>();
            }
        }

        public int Count => _queue.Count;
        public bool IsEmpty => _queue.Count == 0;

        public T GetNoWait()
        {
            if (_queue.TryTake(out T item))
            {
                return item;
            }
            throw new EmptyException("The AgentManagerQueue is empty.");
        }

        public void Put(T item)
        {
            if (!_queue.TryAdd(item))
            {
                // This can happen if the queue is bounded and full. The Python version
                // would block, but here we might need to decide on a strategy.
                // For now, we'll just ignore if it fails to add immediately.
            }
        }
    }


    public class AgentManager : AgentProcessor
    {
        // public object PolicyQueue; public object TrajectoryQueue; public AgentManager(Policy p, string id, object sr, object th, bool threaded
        public AgentManagerQueue<Trajectory> TrajectoryQueue { get; }
        public AgentManagerQueue<Policy> PolicyQueue { get; }

        public AgentManager(
            Policy policy,
            string behaviorId,
            StatsReporter statsReporter,
            int maxTrajectoryLength,
            bool threaded = true)
            : base(policy, behaviorId, statsReporter, maxTrajectoryLength)
        {
            int trajectoryQueueLen = threaded ? 20 : 0;
            TrajectoryQueue = new AgentManagerQueue<Trajectory>(behaviorId, maxlen: trajectoryQueueLen);
            PolicyQueue = new AgentManagerQueue<Policy>(behaviorId, maxlen: 0);
            PublishTrajectoryQueue(TrajectoryQueue);
        }

        public void RecordEnvironmentStats(EnvironmentStats envStats, int workerId)
        {
            foreach (var statPair in envStats)
            {
                var statName = statPair.Key;
                foreach (var (val, aggType) in statPair.Value)
                {
                    switch (aggType)
                    {
                        case StatsAggregationMethod.AVERAGE:
                        case StatsAggregationMethod.SUM:
                        case StatsAggregationMethod.HISTOGRAM:
                            _statsReporter.AddStat(statName, val, aggType);
                            break;
                        case StatsAggregationMethod.MOST_RECENT:
                            if (workerId == 0)
                            {
                                _statsReporter.SetStat(statName, val);
                            }
                            break;
                        default:
                            throw new Exception($"Unknown StatsAggregationMethod encountered. {aggType}");
                    }
                }
            }
        }
    }

// Dummy classes and structs for compilation
    public struct GlobalAgentId { public int workerId; public int agentId; }
    public struct GlobalGroupId { public int workerId; public int groupId; }
    public class AgentExperience {
        public List<float[]> Obs;
        public float Reward;
        public bool Done;
        public ActionTuple Action;
        public LogProbsTuple ActionProbs;
        public bool[] ActionMask;
        public float[] PrevAction;
        public bool Interrupted;
        public float[] Memory;
        public List<AgentStatus> GroupStatus;
        public float GroupReward;
    }

    public class ActionTuple
    {
        public float[] Continuous { get; set; }
        public int[] Discrete { get; set; }
    }

    public class AgentStatus { public List<float[]> Obs; public float Reward; public ActionTuple Action; public bool Done; }
    public class DecisionStep : IStep {
        public int AgentId { get; set; }
        public int GroupId { get; set; }
        public float Reward { get; set; }
        public float GroupReward { get; set; }
        public List<float[]> Obs { get; set; }
        public bool[] ActionMask { get; set; }
    }
    public class TerminalStep : IStep {
        public int AgentId { get; set; }
        public int GroupId { get; set; }
        public float Reward { get; set; }
        public float GroupReward { get; set; }
        public List<float[]> Obs { get; set; }
        public bool Interrupted { get; set; }
    }
    public interface IStep { int AgentId { get; set; } int GroupId { get; set; } float Reward { get; set; } float GroupReward { get; set; } List<float[]> Obs { get; set; } }
    public class DecisionSteps { public Dictionary<int, DecisionStep> Values; public Dictionary<int, int> AgentIdToIndex; }
    public class TerminalSteps { public Dictionary<int, TerminalStep> Values; public Dictionary<int, int> AgentIdToIndex; }
    public class ActionInfo { public int[] AgentIds; public ActionInfoOutputs Outputs; }
    public class ActionInfoOutputs : Dictionary<string, object> { }

    public class StatsReporter {
        public StatsReporter(string brainName)
        {
            
        }
        
        public void AddStat(string name, float val, StatsAggregationMethod agg = StatsAggregationMethod.AVERAGE) { } public void SetStat(string name, float val) { }

        public void WriteStats(int step)
        {
            throw new NotImplementedException();
        }
    }
    public class LogProbsTuple { public static LogProbsTuple EmptyLogProbs() => new LogProbsTuple();
        public object Continuous { get; set; }
        public object Discrete { get; set; }
    }
    public class EnvironmentStats : Dictionary<string, List<(float, StatsAggregationMethod)>> { }
    public enum StatsAggregationMethod { AVERAGE, SUM, HISTOGRAM, MOST_RECENT }

    public class Policy
    {
             public BehaviorSpec behavior_spec;
     public int export_memory_size;
     public object actor;
        public void IncrementStep(int n) { }
             public int SequenceLength;
     public int GetCurrentStep() => 0;
        public bool UseRecurrent; public void SavePreviousAction(GlobalAgentId[] ids, float[] action) { } public float[][] RetrievePreviousMemories(GlobalAgentId[] ids) => null; public float[][] RetrievePreviousAction(GlobalAgentId[] ids) => null; public void RemovePreviousAction(GlobalAgentId[] ids) { } public void RemoveMemories(GlobalAgentId[] ids) { }
    }
}