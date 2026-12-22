using System;

namespace SlotGame.Core
{
    /// <summary>
    /// Abstraction over random number generation so slot outcomes are fair at runtime
    /// and deterministic/injectable during automated unit testing.
    /// </summary>
    public interface IRandomNumberGenerator
    {
        /// <summary>
        /// Returns a random integer in [minInclusive, maxExclusive).
        /// </summary>
        int NextInt(int minInclusive, int maxExclusive);
    }

    /// <summary>
    /// Default runtime RNG backed by System.Random.
    /// Note: For real-money gambling servers, this would be replaced by a server-side CSPRNG;
    /// for a client-side Unity simulation, System.Random with a time/guid seed provides uniform distribution.
    /// </summary>
    public sealed class SystemRandomGenerator : IRandomNumberGenerator
    {
        private readonly Random _random;

        public SystemRandomGenerator()
        {
            _random = new Random(Guid.NewGuid().GetHashCode());
        }

        public SystemRandomGenerator(int seed)
        {
            _random = new Random(seed);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            return _random.Next(minInclusive, maxExclusive);
        }
    }
}
