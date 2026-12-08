namespace NuclearesController.Controllers;
internal class SecondaryController : BaseController {
    private const float secondaryPressureTarget = 60f;
    private const float secondaryVolumeTarget = 30_000;
    private const float secondaryVolumeMax = 48_000;
    private const float secondaryVolumeTargetmaxSpeed = 1f;
    private List<PID> primPumpPid = [];

    public override async Task ReInitAsync() {
        primPumpPid.Clear();
        for (int i = 0; i <= 2; i++) {
            this.primPumpPid.Add(new PID(0.25, 0.02, 0, await GetVariableAsync<float>($"COOLANT_CORE_CIRCULATION_PUMP_{i}_ORDERED_SPEED"), false, (5, 100)));
        }
    }

    protected override async Task OnNewTimestampAsync() {
        var pumpSpeeds = new List<string>();
        for (int i = 0; i <= 2; i++) {
            if (Math.Abs(await GetVariableAsync<float>($"STEAM_TURBINE_{i}_RPM") - 3060) < 10) {
                var mscv = await GetVariableAsync<float>($"MSCV_{i}_OPENING_ACTUAL");
                var bypass = await GetVariableAsync<float>($"STEAM_TURBINE_{i}_BYPASS_ACTUAL");
                var volume = await GetVariableAsync<float>($"COOLANT_SEC_{i}_VOLUME");                
                var vspeed = Math.Clamp((secondaryVolumeTarget - volume) / 5_000, -secondaryVolumeTargetmaxSpeed, secondaryVolumeTargetmaxSpeed);
                var desiredSpeed = volume > secondaryVolumeMax ? 1 : (mscv + bypass / 10f) * 5 + vspeed;
                SetVariable($"COOLANT_SEC_CIRCULATION_PUMP_{i}_ORDERED_SPEED", desiredSpeed);

                var secPressure = await GetVariableAsync<float>($"COOLANT_SEC_{i}_PRESSURE");
                var primPumpSpeed = this.primPumpPid[i].Step(CurrentTimestamp, secondaryPressureTarget, secPressure);
                SetVariable($"COOLANT_CORE_CIRCULATION_PUMP_{i}_ORDERED_SPEED", primPumpSpeed);
                pumpSpeeds.Add(primPumpSpeed.ToString("N2"));
            } else {
                pumpSpeeds.Add("uncontrolled");
            }
        }

        Print($"New primary pump speed: {string.Join(", ", pumpSpeeds)}");
    }
}
