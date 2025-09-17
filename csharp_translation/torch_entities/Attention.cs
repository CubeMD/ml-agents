using System;
using System.Collections.Generic;

namespace mla
{
    // using MLAgents.TorchUtils; // Placeholder for torch

    public static class AttentionUtils
    {
        /// <summary>
        /// Takes a List of Tensors and returns a List of mask Tensor with 1 if the input was
        /// all zeros (on dimension 2) and 0 otherwise. This is used in the Attention
        /// layer to mask the padding observations.
        /// </summary>
        public static List<object> GetZeroEntitiesMask(List<object> entities) // List<torch.Tensor>
        {
            throw new NotImplementedException();
        }
    }

    public class MultiHeadAttention : NNModule
    {
        private const float NEG_INF = -1e6f;
        private readonly int _nHeads;
        private readonly int _headSize;
        private readonly int _embeddingSize;

        /// <summary>
        /// Multi Head Attention module.
        /// </summary>
        public MultiHeadAttention(int embeddingSize, int numHeads)
        {
            throw new NotImplementedException();
        }

        public (object, object) Forward(object query, object key, object value, int nQ, int nK, object keyMask = null)
        {
            throw new NotImplementedException();
        }
    }

    public class EntityEmbedding : NNModule
    {
        private int _selfSize;
        private readonly int _entitySize;
        private readonly int _entityNumMaxElements;
        private readonly int _embeddingSize;
        private LinearEncoder _selfEntEncoder;

        /// <summary>
        /// Constructs an EntityEmbedding module.
        /// </summary>
        public EntityEmbedding(int entitySize, int? entityNumMaxElements, int embeddingSize)
        {
            throw new NotImplementedException();
        }

        public void AddSelfEmbedding(int size)
        {
            throw new NotImplementedException();
        }

        public object Forward(object xSelf, object entities) // torch.Tensor
        {
            throw new NotImplementedException();
        }
    }

    public class ResidualSelfAttention : NNModule
    {
        private const float EPSILON = 1e-7f;
        private readonly int? _maxNumEnt;
        private readonly MultiHeadAttention _attention;
        private readonly object _fcQ; // Should be a layer
        private readonly object _fcK;
        private readonly object _fcV;
        private readonly object _fcOut;
        private readonly LayerNorm _embeddingNorm;
        private readonly LayerNorm _residualNorm;

        /// <summary>
        /// Constructs a ResidualSelfAttention module.
        /// </summary>
        public ResidualSelfAttention(int embeddingSize, int? entityNumMaxElements = null, int numHeads = 4)
        {
            throw new NotImplementedException();
        }

        public object Forward(object inp, List<object> keyMasks) // torch.Tensor
        {
            throw new NotImplementedException();
        }
    }
}