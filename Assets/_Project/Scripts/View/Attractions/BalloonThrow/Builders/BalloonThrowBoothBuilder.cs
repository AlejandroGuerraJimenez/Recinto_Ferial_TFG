using Fairground.Core.Attractions;
using Fairground.View.Attractions.BalloonThrow.Factories;
using UnityEngine;

namespace Fairground.View.Attractions.BalloonThrow.Builders
{
    /// <summary>
    /// The dart machine, its targets and mines, and the darts in its rack. The shared shell builds the booth around them.
    /// </summary>
    public sealed class BalloonThrowBoothBuilder : BoothBuilder
    {
        readonly BalloonThrowMachineFactory _machineFactory = new BalloonThrowMachineFactory();
        readonly ThrowableBallFactory _ballFactory = new ThrowableBallFactory();
        readonly BalloonTargetFactory _balloonFactory = new BalloonTargetFactory();
        readonly BombTargetFactory _bombFactory = new BombTargetFactory();
        readonly StartPokeFactory _pokeFactory = new StartPokeFactory();

        /// <summary>START cap and LEDs of the machine.</summary>
        public BalloonThrowMachineView Machine { get; private set; }

        public BalloonTargetView[] Balloons { get; private set; }

        public BombTargetView[] Bombs { get; private set; }

        /// <summary>The darts in the console rack. A throw takes one of them.</summary>
        public DartRackView Spawner { get; private set; }

        public BalloonThrowBoothBuilder(GameObject xrOriginPrefab)
            : base(BalloonThrowBoothLayout.Props(), xrOriginPrefab)
        {
        }

        protected override void OnEnvironmentReady(Transform environmentRoot)
        {
            Transform skull = environmentRoot != null ? environmentRoot.Find("Skull") : null;
            if (skull != null)
                skull.gameObject.SetActive(false);
        }

        protected override void OnRigReady(GameObject xrOrigin) => _pokeFactory.Attach(xrOrigin);

        protected override void OnBoothReady()
        {
            if (Machine != null)
                PlayAreaGuard.Attach(XrOrigin, Machine.transform, PlayAreaCatalog.BalloonThrow());
        }

        protected override void BuildGameplay()
        {
            Machine = _machineFactory.Create();
            Track(Machine != null ? Machine.transform : null);

            Balloons = _balloonFactory.CreateRow(BalloonThrowBalance.BalloonCount);
            if (Balloons != null && Balloons.Length > 0 && Balloons[0] != null)
                Track(Balloons[0].transform.parent);

            Bombs = _bombFactory.CreateAll();
            if (Bombs != null && Bombs.Length > 0 && Bombs[0] != null)
                Track(Bombs[0].transform.parent);

            if (Machine != null)
            {
                Spawner = BalloonThrowMachineFactory.CreateDartRack(_ballFactory.CreateTemplate(), Machine.transform);
                Track(Spawner != null ? Spawner.transform : null);
            }
        }
    }
}
