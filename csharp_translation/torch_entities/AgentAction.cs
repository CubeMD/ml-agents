using System;
using System.Collections.Generic;

// using MLAgents.Trainers.Buffer;
// using MLAgents.TorchUtils; // Placeholder for torch
// using MLAgents.Envs;

namespace mla
{
    /// <summary>
    /// A NamedTuple containing the tensor for continuous actions and list of tensors for
    /// discrete actions. Utility functions provide numpy <=> tensor conversions to be
    /// sent as actions to the environment manager as well as used by the optimizers.
    /// </summary>
    public class AgentAction
    {
        public object ContinuousTensor { get; } // torch.Tensor
        public List<object> DiscreteList { get; } // List<torch.Tensor>

        public AgentAction(object continuousTensor, List<object> discreteList)
        {
            ContinuousTensor = continuousTensor;
            DiscreteList = discreteList;
        }

        /// <summary>
        /// Returns the discrete action list as a stacked tensor
        /// </summary>
        public object DiscreteTensor // torch.Tensor
        {
            get { throw new NotImplementedException(); }
        }

        /// <summary>
        /// Returns an AgentAction with the continuous and discrete tensors slices
        /// from index start to index end.
        /// </summary>
        public AgentAction Slice(int start, int end)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Returns an ActionTuple
        /// </summary>
        public ActionTuple ToActionTuple(bool clip = false)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// A static method that accesses continuous and discrete action fields in an AgentBuffer
        /// and constructs the corresponding AgentAction from the retrieved np arrays.
        /// </summary>
        public static AgentAction FromBuffer(AgentBuffer buff)
        {
            throw new NotImplementedException();
        }

        private static List<AgentAction> GroupAgentActionFromBuffer(
            AgentBuffer buff, BufferKey contActionKey, BufferKey discActionKey)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// A static method that accesses next group continuous and discrete action fields in an AgentBuffer
        /// and constructs a padded List of AgentActions that represent the group agent actions.
        /// </summary>
        public static List<AgentAction> GroupFromBuffer(AgentBuffer buff)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// A static method that accesses next group continuous and discrete action fields in an AgentBuffer
        /// and constructs a padded List of AgentActions that represent the next group agent actions.
        /// </summary>
        public static List<AgentAction> GroupFromBufferNext(AgentBuffer buff)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Flatten this AgentAction into a single torch Tensor.
        /// </summary>
        public object ToFlat(List<int> discreteBranches) // torch.Tensor
        {
            throw new NotImplementedException();
        }
    }
}
