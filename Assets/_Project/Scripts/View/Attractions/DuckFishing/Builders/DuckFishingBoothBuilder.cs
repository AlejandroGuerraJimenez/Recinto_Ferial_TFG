using Fairground.Core.Attractions;
using Fairground.View.Attractions.DuckFishing.Factories;
using UnityEngine;

namespace Fairground.View.Attractions.DuckFishing.Builders
{
    /// <summary>
    /// The duck booth with its tank, the ducks, the catch tray and the rod. The shared shell builds the ground around them.
    /// </summary>
    public sealed class DuckFishingBoothBuilder : BoothBuilder
    {
        readonly DuckFishingMachineFactory _machineFactory = new DuckFishingMachineFactory();
        readonly DuckTargetFactory _duckFactory = new DuckTargetFactory();
        readonly FishingRodFactory _rodFactory = new FishingRodFactory();

        /// <summary>The booth with its tank.</summary>
        public DuckFishingMachineView Machine { get; private set; }

        /// <summary>The water surface; the ducks circle around it.</summary>
        public Transform Pond => Machine != null ? Machine.Pond : null;

        public DuckTargetView[] Ducks { get; private set; }

        public FishingRodView Rod { get; private set; }

        public DuckPen Pen { get; private set; }

        public DuckFishingBoothBuilder(GameObject xrOriginPrefab)
            : base(DuckFishingBoothLayout.Props(), xrOriginPrefab)
        {
        }

        protected override void OnRigReady(GameObject xrOrigin) => new StartPokeFactory().Attach(xrOrigin);

        protected override void OnBoothReady()
        {
            if (Machine != null)
                PlayAreaGuard.Attach(XrOrigin, Machine.transform, PlayAreaCatalog.DuckFishing());
        }

        protected override void BuildGameplay()
        {
            Machine = _machineFactory.Create();
            Track(Machine != null ? Machine.transform : null);
            if (Machine != null)
                Machine.EnsureStartButton();

            // The pen hangs on the booth, so the booth's own root carries it into the site.
            Pen = DuckPen.Create(Machine.transform, DuckFishingBalance.DuckCount);
            Ducks = _duckFactory.CreateRing(Pond, DuckFishingBalance.DuckCount);
            Rod = _rodFactory.Create(XrOrigin);
        }
    }
}
