// 交易数据由章节对话和交易界面共用。
public static class TradeUI
{
    public struct TradeItem
    {
        public string name;
        public string desc;
        public int cost;
        public int deltaP;
        public int deltaE;
        public int deltaA;
        public int deltaG;
    }

    public static readonly TradeItem[] TradeItems = {
        new TradeItem { name = "小额兑换", desc = "繁荣+5  生态-2", cost = 3, deltaP = 5, deltaE = -2, deltaA = 0, deltaG = 0 },
        new TradeItem { name = "中额兑换", desc = "繁荣+12  生态-6", cost = 8, deltaP = 12, deltaE = -6, deltaA = 0, deltaG = 0 },
        new TradeItem { name = "大额兑换", desc = "繁荣+25  生态-15", cost = 15, deltaP = 25, deltaE = -15, deltaA = 0, deltaG = 0 },
        new TradeItem { name = "生态修复", desc = "生态+10  繁荣-3", cost = 5, deltaP = -3, deltaE = 10, deltaA = 0, deltaG = 0 },
    };

}
