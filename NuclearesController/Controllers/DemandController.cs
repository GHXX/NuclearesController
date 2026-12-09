namespace NuclearesController.Controllers;
internal class DemandController : BaseController {
    private List<PID> mscvPids = [];

    public override async Task ReInitAsync() {
        mscvPids.Clear();
        for (int i = 2; i <= 2; i++) {
            mscvPids.Add(new PID(0.00001, 0.000005, 0, await GetVariableAsync<float>($"MSCV_{i}_OPENING_ACTUAL"), false, (2, 100)));
        }
    }

    protected override async Task OnNewTimestampAsync() {
        var pumpSpeeds = new List<string>();

        bool doControl = (await GetVariableAsync<bool>("GENERATOR_2_BREAKER")) != true;
        if (doControl) {
            var rawDemandKw = (await GetVariableAsync<float>("POWER_DEMAND_MW")) * 1000;
            var resBankCapacityKw = (await GetVariableAsync<float>("RES_ABSORPTION_CAPACITY_MW")) * 1000;
            var resBankSafeCapacityKw = resBankCapacityKw * 0.25;
            var targetPowerTotalKw = rawDemandKw + resBankSafeCapacityKw;
            var pid = mscvPids.Single();
            var producedPower = (await GetVariableAsync<float>("GENERATOR_2_KW"));
            var newMscv = pid.Step(CurrentTimestamp, targetPowerTotalKw, producedPower);
            SetVariable($"MSCV_2_OPENING_ORDERED", newMscv);
            Print($"[Loop C only!!] New MSCV2: {newMscv:N2}%; Producing {100 * producedPower / rawDemandKw:N2}%");
        } else {
            Print($"[Loop C only!!] New MSCV2: uncontrolled, Gen2 breaker open");
        }
    }
}
