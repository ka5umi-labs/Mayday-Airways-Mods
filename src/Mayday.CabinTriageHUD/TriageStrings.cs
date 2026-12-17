using Mayday.Passengers;

namespace Mayday.CabinTriageHUD
{
    internal static class TriageStrings
    {
        public static string HeaderTitle(bool zh) => zh ? "客舱危机看板" : "CABIN TRIAGE";
        public static string AllClear(bool zh) => zh ? "客舱一切正常" : "All clear";
        public static string MoreItems(bool zh, int extra) => zh ? $"+{extra} 项更多待办..." : $"+{extra} more tasks...";
        public static string HintKeys(bool zh, string toggleKey, string collapseKey) =>
            zh ? $"[{toggleKey}] 显隐  [{collapseKey}] 折叠" : $"[{toggleKey}] Hide  [{collapseKey}] Fold";

        public static string BadgeFire(bool zh) => zh ? "火情" : "FIRE";
        public static string BadgeDoor(bool zh) => zh ? "舱门" : "DOOR";
        public static string BadgeHull(bool zh) => zh ? "机身" : "HULL";
        public static string BadgeEngine(bool zh) => zh ? "引擎" : "ENG";
        public static string BadgeOven(bool zh) => zh ? "烤炉" : "OVEN";
        public static string BadgeHotWater(bool zh) => zh ? "热水" : "H2O";
        public static string BadgeCoffee(bool zh) => zh ? "咖啡" : "COF";
        public static string BadgeGalley(bool zh) => zh ? "厨房" : "GAL";
        public static string BadgeLav(bool zh) => zh ? "厕所" : "LAV";
        public static string BadgeMess(bool zh) => zh ? "清洁" : "MESS";
        public static string BadgePax(bool zh) => zh ? "乘客" : "PAX";

        public static string LabelFire(bool zh, string tag)
        {
            if (string.IsNullOrEmpty(tag))
                return zh ? "客舱起火!" : "Cabin fire!";
            return zh ? $"起火 ({tag})" : $"Fire ({tag})";
        }

        public static string LabelEngineFire(bool zh, int idx) =>
            zh ? $"#{idx} 引擎起火!" : $"Engine #{idx} FIRE!";

        public static string LabelLooseDoor(bool zh) => zh ? "舱门松动 (速锤!)" : "Loose door (HAMMER!)";
        public static string LabelDepressurized(bool zh) => zh ? "客舱失压!" : "Depressurized!";
        public static string LabelHullBreach(bool zh) => zh ? "机身破损!" : "Hull breach!";
        public static string LabelLowPressure(bool zh) => zh ? "舱压偏低" : "Low cabin pressure";

        public static string LabelGalleyOverload(bool zh) => zh ? "厨房电路过载!" : "Galley overload!";
        public static string LabelGalleyFireWarn(bool zh) => zh ? "设备过热起火预警!" : "Appliance overheat!";
        public static string LabelOvenRumble(bool zh) => zh ? "烤炉剧震/即将炸裂!" : "Oven rumbling!";
        public static string LabelOvenCook(bool zh) => zh ? "烤炉加热中" : "Oven cooking";
        public static string LabelOvenJammed(bool zh) => zh ? "烤炉卡死/故障" : "Oven jammed";
        public static string LabelOvenBroken(bool zh) => zh ? "烤炉损坏" : "Oven broken";
        public static string LabelHotWaterRun(bool zh) => zh ? "热水机运行中" : "Hot water running";
        public static string LabelHotWaterBroken(bool zh) => zh ? "热水机故障" : "Hot water broken";
        public static string LabelCoffeeBrew(bool zh) => zh ? "咖啡冲泡中" : "Coffee brewing";
        public static string LabelCoffeeBroken(bool zh) => zh ? "咖啡机故障" : "Coffee broken";
        public static string LabelOutletBroken(bool zh) => zh ? "厨房插座故障" : "Galley outlet broken";
        public static string LabelNoCups(bool zh) => zh ? "纸杯已空" : "Out of cups";
        public static string LabelNoCapsules(bool zh) => zh ? "咖啡胶囊已空" : "Out of coffee pods";

        public static string LabelLavClogged(bool zh) => zh ? "厕所堵塞!" : "Toilet clogged!";
        public static string LabelLavFilth(bool zh, int stage) =>
            zh ? $"厕所严重脏污 (L{stage})" : $"Lavatory filth (L{stage})";
        public static string LabelLavLight(bool zh) => zh ? "厕所灯损坏" : "Lav light broken";

        public static string LabelHijacker(bool zh) => zh ? "劫机者现身!" : "HIJACKER!";
        public static string LabelSmoking(bool zh) => zh ? "违规吸烟!" : "Smoking!";
        public static string LabelPanicking(bool zh) => zh ? "乘客恐慌" : "Panicking";
        public static string LabelRaging(bool zh) => zh ? "乘客暴走/闹事" : "Raging / Unruly";
        public static string LabelDrunk(bool zh) => zh ? "醉酒闹事" : "Drunk passenger";
        public static string LabelBrat(bool zh) => zh ? "熊孩子捣乱" : "Brat acting up";

        public static string RequestName(bool zh, RequestType req)
        {
            switch (req)
            {
                case RequestType.Coffee: return zh ? "咖啡" : "Coffee";
                case RequestType.Tea: return zh ? "热茶" : "Tea";
                case RequestType.Water: return zh ? "水" : "Water";
                case RequestType.Soda: return zh ? "汽水" : "Soda";
                case RequestType.Juice: return zh ? "果汁" : "Juice";
                case RequestType.Snack: return zh ? "零食" : "Snack";
                case RequestType.Burger: return zh ? "汉堡" : "Burger";
                case RequestType.Cheeseburger: return zh ? "芝士汉堡" : "Cheeseburger";
                case RequestType.Pizza: return zh ? "披萨" : "Pizza";
                case RequestType.Noodles: return zh ? "泡面" : "Noodles";
                case RequestType.Blanket: return zh ? "毛毯" : "Blanket";
                case RequestType.AirsickBag: return zh ? "呕吐袋" : "Airsick Bag";
                case RequestType.Toy: return zh ? "玩具" : "Toy";
                case RequestType.Toilet: return zh ? "想上厕所" : "Needs Toilet";
                case RequestType.Calm: return zh ? "需要安抚" : "Calm Down";
                case RequestType.Beer: return zh ? "啤酒" : "Beer";
                default: return req.ToString();
            }
        }

        public static string MessSummary(bool zh, int vomit, int toilet, int other)
        {
            if (zh)
            {
                if (vomit > 0 && toilet > 0) return $"呕吐物×{vomit} / 污水×{toilet}";
                if (vomit > 0) return other > 0 ? $"呕吐物×{vomit} (+{other} 污渍)" : $"呕吐物×{vomit}";
                if (toilet > 0) return other > 0 ? $"厕所溢水×{toilet} (+{other} 污渍)" : $"厕所溢水×{toilet}";
                return $"客舱污渍×{other}";
            }

            if (vomit > 0 && toilet > 0) return $"Vomit x{vomit} / Sewage x{toilet}";
            if (vomit > 0) return other > 0 ? $"Vomit x{vomit} (+{other} spills)" : $"Vomit x{vomit}";
            if (toilet > 0) return other > 0 ? $"Toilet flood x{toilet} (+{other} spills)" : $"Toilet flood x{toilet}";
            return $"Cabin spills x{other}";
        }
    }
}
