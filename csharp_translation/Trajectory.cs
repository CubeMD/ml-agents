using System.Collections.Generic;
using System.Linq;

namespace mla
{
    // Assuming these namespaces will be created based on the project structure.
// using MLAgents.Trainers.Buffer;
// using MLAgents.Trainers.TorchEntities;


    public static class ObsUtil
    {
        public static (ObservationKeyPrefix, int) GetNameAt(int index)
        {
            return (ObservationKeyPrefix.OBSERVATION, index);
        }

        public static (ObservationKeyPrefix, int) GetNameAtNext(int index)
        {
            return (ObservationKeyPrefix.NEXT_OBSERVATION, index);
        }

        // public static List<float[]> FromBuffer(AgentBuffer batch, int numObs)
        // {
        //     var result = new List<float[]>();
        //     for (int i = 0; i < numObs; i++)
        //     {
        //         result.Add(batch[GetNameAt(i).Item2.]);
        //     }
        //     return result;
        // }
        //
        // public static List<float[]> FromBufferNext(AgentBuffer batch, int numObs)
        // {
        //     var result = new List<float[]>();
        //     for (int i = 0; i < numObs; i++)
        //     {
        //         result.Add((float[])batch[GetNameAtNext(i).Item2]);
        //     }
        //     return result;
        // }
    }

    public static class GroupObsUtil
    {
        public static (ObservationKeyPrefix, int) GetNameAt(int index)
        {
            return (ObservationKeyPrefix.GROUP_OBSERVATION, index);
        }

        public static (ObservationKeyPrefix, int) GetNameAtNext(int index)
        {
            return (ObservationKeyPrefix.NEXT_GROUP_OBSERVATION, index);
        }

        private static List<List<T>> TransposeListOfLists<T>(List<List<T>> listList)
        {
            if (listList == null || listList.Count == 0)
                return new List<List<T>>();

            return Enumerable.Range(0, listList[0].Count)
                .Select(i => listList.Select(list => list[i]).ToList())
                .ToList();
        }

        // public static List<List<float[]>> FromBuffer(AgentBuffer batch, int numObs)
        // {
        //     var separatedObs = new List<List<float[]>>();
        //     for (int i = 0; i < numObs; i++)
        //     {
        //         // Assuming PaddedNumpyArray has a method to convert to List<float[]>
        //         // and handle padding. This is a simplification.
        //         separatedObs.Add((List<float[]>)batch[GetNameAt(i)]);
        //     }
        //     return TransposeListOfLists(separatedObs);
        // }
        //
        // public static List<List<float[]>> FromBufferNext(AgentBuffer batch, int numObs)
        // {
        //     var separatedObs = new List<List<float[]>>();
        //     for (int i = 0; i < numObs; i++)
        //     {
        //         separatedObs.Add((List<float[]>)batch[GetNameAtNext(i)]);
        //     }
        //     return TransposeListOfLists(separatedObs);
        // }
    }


    public class Trajectory
    {
        public List<AgentExperience> Steps { get; }
        public List<float[]> NextObs { get; }
        public List<List<float[]>> NextGroupObs { get; }
        public string AgentId { get; }
        public string BehaviorId { get; }

        public Trajectory(List<AgentExperience> steps, List<float[]> nextObs, List<List<float[]>> nextGroupObs, string agentId, string behaviorId)
        {
            Steps = steps;
            NextObs = nextObs;
            NextGroupObs = nextGroupObs;
            AgentId = agentId;
            BehaviorId = behaviorId;
        }

        // public AgentBuffer ToAgentBuffer()
        // {
        //     var agentBufferTrajectory = new AgentBuffer();
        //     var obs = Steps[0].Obs;
        //
        //     for (int step = 0; step < Steps.Count; step++)
        //     {
        //         var exp = Steps[step];
        //         bool isLastStep = step == Steps.Count - 1;
        //         var nextObs = isLastStep ? NextObs : Steps[step + 1].Obs;
        //
        //         int numObs = obs.Count;
        //         for (int i = 0; i < numObs; i++)
        //         {
        //             agentBufferTrajectory[ObsUtil.GetNameAt(i).Item2].Add(obs[i]);
        //             agentBufferTrajectory[ObsUtil.GetNameAtNext(i).Item2].Add(nextObs[i]);
        //         }
        //
        //         var teammateContinuousActions = new List<float[]>();
        //         var teammateDiscreteActions = new List<int[]>();
        //         var teammateRewards = new List<float>();
        //         foreach (var groupStatus in exp.GroupStatus)
        //         {
        //             teammateRewards.Add(groupStatus.Reward);
        //             teammateContinuousActions.Add(groupStatus.Action.Continuous);
        //             teammateDiscreteActions.Add(groupStatus.Action.Discrete);
        //         }
        //
        //         agentBufferTrajectory[(int)BufferKey.GROUP_CONTINUOUS_ACTION].Add(teammateContinuousActions);
        //         agentBufferTrajectory[(int)BufferKey.GROUP_DISCRETE_ACTION].Add(teammateDiscreteActions);
        //         agentBufferTrajectory[(int)BufferKey.GROUPMATE_REWARDS].Add(teammateRewards);
        //         agentBufferTrajectory[(int)BufferKey.GROUP_REWARD].Add(exp.GroupReward);
        //     
        //         // Simplified next action logic
        //         var teammateContNextActions = new List<float[]>();
        //         var teammateDiscNextActions = new List<int[]>();
        //         var nextGroupStatus = isLastStep ? exp.GroupStatus : Steps[step + 1].GroupStatus;
        //         foreach (var groupStatus in nextGroupStatus)
        //         {
        //             teammateContNextActions.Add(groupStatus.Action.Continuous);
        //             teammateDiscNextActions.Add(groupStatus.Action.Discrete);
        //         }
        //         agentBufferTrajectory[(int)BufferKey.GROUP_NEXT_CONT_ACTION].Add(teammateContNextActions);
        //         agentBufferTrajectory[(int)BufferKey.GROUP_NEXT_DISC_ACTION].Add(teammateDiscNextActions);
        //
        //
        //         for (int i = 0; i < numObs; i++)
        //         {
        //             var ithGroupObs = exp.GroupStatus.Select(gs => gs.Obs[i]).ToList();
        //             agentBufferTrajectory[GroupObsUtil.GetNameAt(i).Item2].Add(ithGroupObs);
        //
        //             var ithGroupObsNext = new List<float[]>();
        //             if (isLastStep)
        //             {
        //                 ithGroupObsNext.AddRange(NextGroupObs.Select(o => o[i]));
        //             }
        //             else
        //             {
        //                 var nextExpGroupStatus = Steps[step + 1].GroupStatus;
        //                 ithGroupObsNext.AddRange(nextExpGroupStatus.Select(gs => gs.Obs[i]));
        //             }
        //             agentBufferTrajectory[GroupObsUtil.GetNameAtNext(i).Item2].Add(ithGroupObsNext);
        //         }
        //
        //
        //         if (exp.Memory != null)
        //         {
        //             agentBufferTrajectory[(int)BufferKey.MEMORY].Add(exp.Memory);
        //         }
        //
        //         agentBufferTrajectory[(int)BufferKey.MASKS].Add(1.0f);
        //         agentBufferTrajectory[(int)BufferKey.DONE].Add(exp.Done);
        //         agentBufferTrajectory[(int)BufferKey.GROUP_DONES].Add(exp.GroupStatus.Select(s => s.Done).ToList());
        //
        //         agentBufferTrajectory[(int)BufferKey.CONTINUOUS_ACTION].Add(exp.Action.Continuous);
        //         agentBufferTrajectory[(int)BufferKey.DISCRETE_ACTION].Add(exp.Action.Discrete);
        //
        //         float[] contNextActions;
        //         int[] discNextActions;
        //         if (!isLastStep)
        //         {
        //             var nextAction = Steps[step + 1].Action;
        //             contNextActions = nextAction.Continuous;
        //             discNextActions = nextAction.Discrete;
        //         }
        //         else
        //         {
        //             contNextActions = new float[exp.Action.Continuous.Length];
        //             discNextActions = new int[exp.Action.Discrete.Length];
        //         }
        //         agentBufferTrajectory[(int)BufferKey.NEXT_CONT_ACTION].Add(contNextActions);
        //         agentBufferTrajectory[(int)BufferKey.NEXT_DISC_ACTION].Add(discNextActions);
        //
        //         agentBufferTrajectory[(int)BufferKey.CONTINUOUS_LOG_PROBS].Add(exp.ActionProbs.Continuous);
        //         agentBufferTrajectory[(int)BufferKey.DISCRETE_LOG_PROBS].Add(exp.ActionProbs.Discrete);
        //
        //         if (exp.ActionMask != null)
        //         {
        //             // Simplified mask logic
        //             var mask = exp.ActionMask.Select(b => 1 - (b ? 1 : 0)).ToArray();
        //             agentBufferTrajectory[(int)BufferKey.ACTION_MASK].Add(mask);
        //         }
        //         else
        //         {
        //             agentBufferTrajectory[(int)BufferKey.ACTION_MASK].Add(new float[exp.Action.Discrete.Length]);
        //         }
        //
        //         agentBufferTrajectory[(int)BufferKey.PREV_ACTION].Add(exp.PrevAction);
        //         agentBufferTrajectory[(int)BufferKey.ENVIRONMENT_REWARDS].Add(exp.Reward);
        //
        //         obs = nextObs;
        //     }
        //     return agentBufferTrajectory;
        // }

        public bool DoneReached => Steps.Last().Done;
        public bool AllGroupDonesReached => Steps.Last().GroupStatus.All(s => s.Done);
        public bool Interrupted => Steps.Last().Interrupted;
    }


// Dummy classes and enums for compilation
    public enum ObservationKeyPrefix { OBSERVATION, NEXT_OBSERVATION, GROUP_OBSERVATION, NEXT_GROUP_OBSERVATION }
    public enum BufferKey {
        GROUP_CONTINUOUS_ACTION, GROUP_DISCRETE_ACTION, GROUPMATE_REWARDS, GROUP_REWARD,
        GROUP_NEXT_CONT_ACTION, GROUP_NEXT_DISC_ACTION, MEMORY, MASKS, DONE, GROUP_DONES,
        CONTINUOUS_ACTION, DISCRETE_ACTION, NEXT_CONT_ACTION, NEXT_DISC_ACTION,
        CONTINUOUS_LOG_PROBS, DISCRETE_LOG_PROBS, ACTION_MASK, PREV_ACTION, ENVIRONMENT_REWARDS, ADVANTAGES
    }
}