using Fairground.View.Attractions.PunchingBall.Factories;
using UnityEngine;

namespace Fairground.View.Attractions.PunchingBall.Builders
{
    /// <summary>
    /// Punch pad and power meter. The shared shell builds the booth around them.
    /// </summary>
    public sealed class PunchingBallBoothBuilder : BoothBuilder
    {
        readonly PunchPadFactory _padFactory = new PunchPadFactory();
        readonly ControllerFistFactory _fistFactory = new ControllerFistFactory();

        public PunchPadView Pad { get; private set; }

        public PunchPowerMeterView Meter { get; private set; }

        public PunchScoreScreenView Score { get; private set; }

        public PunchStartButtonView Start { get; private set; }

        public PunchingBallBoothBuilder(GameObject xrOriginPrefab)
            : base(PunchingBallBoothLayout.Props(), xrOriginPrefab)
        {
        }

        protected override void OnRigReady(GameObject xrOrigin)
        {
            _fistFactory.AttachFists(xrOrigin);
        }

        protected override void OnBoothReady()
        {
            Transform machine = Pad != null ? Pad.transform.root : null;
            if (machine != null)
                PlayAreaGuard.Attach(XrOrigin, machine, PlayAreaCatalog.PunchingBall());
        }

        protected override void BuildGameplay()
        {
            Pad = _padFactory.Create();
            Transform machine = Pad != null ? Pad.transform.root : null;
            Score = machine != null ? machine.GetComponent<PunchScoreScreenView>() : null;
            Start = machine != null ? machine.GetComponentInChildren<PunchStartButtonView>() : null;
            Track(machine);
        }
    }
}
