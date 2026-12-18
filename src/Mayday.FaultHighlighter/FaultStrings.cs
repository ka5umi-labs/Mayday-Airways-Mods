using Mayday.Systems;

namespace Mayday.FaultHighlighter
{
    internal static class FaultStrings
    {
        public static string TagFire(bool zh) => zh ? "起火" : "FIRE";
        public static string TagEngine(bool zh, int idx) => zh ? $"引擎{idx}" : $"ENG{idx}";
        public static string TagDoor(bool zh) => zh ? "舱门" : "DOOR";
        public static string TagHull(bool zh) => zh ? "机身" : "HULL";
        public static string TagWing(bool zh) => zh ? "机翼" : "WING";
        public static string TagFuel(bool zh) => zh ? "油箱" : "FUEL";
        public static string TagGear(bool zh) => zh ? "起落架" : "GEAR";
        public static string TagWheel(bool zh) => zh ? "机轮" : "TIRE";
        public static string TagElec(bool zh) => zh ? "电气" : "ELEC";
        public static string TagAp(bool zh) => zh ? "自驾" : "A/P";
        public static string TagNav(bool zh) => zh ? "导航" : "NAV";
        public static string TagLav(bool zh) => zh ? "厕所" : "LAV";
        public static string TagGalley(bool zh) => zh ? "厨房" : "GAL";

        public static string FireLabel(bool zh, string sourceTag)
        {
            if (string.IsNullOrEmpty(sourceTag))
                return zh ? "明火!" : "FIRE!";
            return zh ? $"起火: {sourceTag}" : $"FIRE: {sourceTag}";
        }

        public static string EngineFire(bool zh) => zh ? "引擎起火!" : "ENGINE FIRE!";
        public static string EngineOverheat(bool zh) => zh ? "过热" : "Overheat";
        public static string EngineOilLeak(bool zh) => zh ? "漏油" : "Oil Leak";
        public static string EngineLowOil(bool zh) => zh ? "缺机油" : "Low Oil";
        public static string EngineCowl(bool zh, CowlState cowl)
        {
            switch (cowl)
            {
                case CowlState.Missing: return zh ? "整流罩脱落" : "Cowl Missing";
                case CowlState.Loose: return zh ? "整流罩松动" : "Cowl Loose";
                case CowlState.Open: return zh ? "整流罩未关" : "Cowl Open";
                default: return zh ? "整流罩" : "Cowl";
            }
        }
        public static string EnginePlugs(bool zh, int dead) => zh ? $"火花塞损坏×{dead}" : $"Plugs x{dead}";
        public static string EngineBattery(bool zh, bool missing) =>
            missing ? (zh ? "缺电池" : "No Battery") : (zh ? "电池耗尽" : "Low Battery");
        public static string EngineNeedsKit(bool zh) => zh ? "需引擎维修包" : "Needs Repair Kit";
        public static string EngineFaultGeneric(bool zh) => zh ? "引擎故障" : "Engine Fault";

        public static string DoorName(bool zh, DoorId id)
        {
            switch (id)
            {
                case DoorId.Main: return zh ? "主舱门" : "Main Door";
                case DoorId.Cargo: return zh ? "货舱门" : "Cargo Door";
                case DoorId.HatchL: return zh ? "左翼出口" : "Left Hatch";
                case DoorId.HatchR: return zh ? "右翼出口" : "Right Hatch";
                case DoorId.Cockpit: return zh ? "驾驶舱门" : "Cockpit Door";
                case DoorId.CargoInner: return zh ? "内货舱门" : "Inner Cargo";
                case DoorId.Ramp: return zh ? "尾舱坡道" : "Tail Ramp";
                default: return id.ToString();
            }
        }

        public static string DoorLoose(bool zh, DoorId id, int secs) =>
            secs > 0
                ? (zh ? $"{DoorName(true, id)}松动 ({secs}s)" : $"{DoorName(false, id)} Loose ({secs}s)")
                : (zh ? $"{DoorName(true, id)}松动!" : $"{DoorName(false, id)} Loose!");

        public static string DoorBomb(bool zh, DoorId id) =>
            zh ? $"{DoorName(true, id)}炸弹!" : $"{DoorName(false, id)} BOMB!";

        public static string DoorJammed(bool zh, DoorId id) =>
            zh ? $"{DoorName(true, id)}卡死" : $"{DoorName(false, id)} Jammed";

        public static string HullBreach(bool zh) => zh ? "机身破洞!" : "Hull Breach!";
        public static string HullSection(bool zh) => zh ? "舱壁裂口!" : "Wall Breach!";
        public static string WingSplit(bool zh, int side) =>
            side == 0
                ? (zh ? "左翼开裂!" : "Left Wing Split!")
                : (zh ? "右翼开裂!" : "Right Wing Split!");

        public static string FuelCapOpen(bool zh, bool isMain) =>
            isMain
                ? (zh ? "主油箱盖未关!" : "Main Fuel Cap Open!")
                : (zh ? "机翼油箱盖未关!" : "Wing Fuel Cap Open!");
        public static string FuelLeak(bool zh) => zh ? "油管泄漏!" : "Fuel Leak!";

        public static string GearJammed(bool zh, int wheel)
        {
            string w = WheelName(zh, wheel);
            return zh ? $"{w}起落架卡住!" : $"{w} Gear Jammed!";
        }

        public static string WheelDamaged(bool zh, int wheel)
        {
            string w = WheelName(zh, wheel);
            return zh ? $"{w}机轮损坏" : $"{w} Wheel Damaged";
        }

        private static string WheelName(bool zh, int wheel)
        {
            switch (wheel)
            {
                case 0: return zh ? "左侧" : "Left";
                case 1: return zh ? "右侧" : "Right";
                case 2: return zh ? "前轮" : "Nose";
                default: return $"#{wheel + 1}";
            }
        }

        public static string ElecBlaze(bool zh) => zh ? "电气箱着火!" : "Elec Panel Fire!";
        public static string ElecTripped(bool zh, int count) =>
            count > 1
                ? (zh ? $"电气面板故障 ({count})" : $"Elec Panel Fault ({count})")
                : (zh ? "电气面板跳闸/缺件" : "Elec Panel Fault");
        public static string ElecBattery(bool zh) => zh ? "电气箱电池异常" : "Panel Battery";
        public static string ApFault(bool zh) => zh ? "自动驾驶模块故障" : "Autopilot Fault";
        public static string NavBroken(bool zh) => zh ? "导航屏幕故障" : "Nav Screen Broken";

        public static string LavClogged(bool zh) => zh ? "厕所堵塞" : "Toilet Clogged";
        public static string GalleyAlert(bool zh, bool fireWarn) =>
            fireWarn ? (zh ? "厨房过热起火预警!" : "Galley Overheat!") : (zh ? "厨房设备故障" : "Galley Fault");
    }
}
