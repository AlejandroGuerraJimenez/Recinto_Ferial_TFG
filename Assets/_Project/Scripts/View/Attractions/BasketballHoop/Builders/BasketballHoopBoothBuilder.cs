using Fairground.View.Attractions.BasketballHoop.Factories;
using UnityEngine;

namespace Fairground.View.Attractions.BasketballHoop.Builders
{
    /// <summary>
    /// Arcade machine (hoop included) and ball spawner. The shared shell builds the booth around them.
    /// </summary>
    public sealed class BasketballHoopBoothBuilder : BoothBuilder
    {
        readonly BasketballMachineFactory _machineFactory = new BasketballMachineFactory();
        readonly BasketballBallFactory _ballFactory = new BasketballBallFactory();
        readonly StartPokeFactory _pokeFactory = new StartPokeFactory();

        public BasketDetectorView Hoop { get; private set; }

        /// <summary>START cap, mesh gate and LEDs of the machine.</summary>
        public BasketballMachineView Machine { get; private set; }

        /// <summary>The machine's ball stock. Balls return to it after every throw.</summary>
        public BallMagazineView Spawner { get; private set; }

        public BasketballHoopBoothBuilder(GameObject xrOriginPrefab)
            : base(BasketballHoopBoothLayout.Props(), xrOriginPrefab)
        {
        }

        protected override void OnRigReady(GameObject xrOrigin) => _pokeFactory.Attach(xrOrigin);

        protected override void OnBoothReady()
        {
            if (Machine != null)
                PlayAreaGuard.Attach(XrOrigin, Machine.transform, PlayAreaCatalog.BasketballHoop());
        }

        protected override void BuildGameplay()
        {
            Hoop = _machineFactory.Create();
            Machine = _machineFactory.Machine;
            Track(Top(Hoop != null ? Hoop.transform : null));

            // No pedestal: the machine's own four balls wait behind the gate and roll down on START; thrown ones stay where they land.
            Spawner = _machineFactory.CreateMagazine(_ballFactory.CreateTemplate(), Machine != null ? Machine.Gate : null, Machine.transform);
            Track(Spawner != null ? Spawner.transform : null);
        }

        public void EnsureBallReady()
        {
            if (Spawner != null && Spawner.CurrentBall == null)
                Spawner.TrySpawnImmediate();
        }

        static Transform Top(Transform node)
        {
            if (node == null)
                return null;

            while (node.parent != null)
                node = node.parent;

            return node;
        }
    }
}
