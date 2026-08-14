namespace LibInventoryImport
{
    public static class Markup
    {
        public static decimal CalculateMarkup(decimal LST_COST, Department department)
        {
            if (LST_COST <= 0m)
            {
                return 0m;
            }

            decimal margin = GetMargin(department);
            decimal price = LST_COST / (1 - margin);
            return Math.Ceiling(price) - 0.01m;
        }

        public static decimal GetMargin(Department department) => department switch
        {
            Department.CUT_FLOWERS => 0.652m,
            Department.RIBBONS_AND_BOWS => 0.59m,
            Department.DESIGN_CUT => 0.59m,
            Department.HOLIDAY_SILK => 0.642m,
            Department.DRIED_AND_SILK => 0.647m,
            Department.CANDLES => 0.642m,
            Department.BALLOONS => 0.647m,
            Department.GREEN_HOUSEPLANTS => 0.695m,
            Department.BLOOM_HOUSEPLANTS => 0.695m,
            Department.POTTED_BULBS_HP => 0.695m,
            Department.POTTERY_INSIDE_AND_OUTSIDE => 0.6032m,
            Department.BEDDING_PLANTS => 0.66m,
            Department.PERENNIALS => 0.6927m,
            Department.VEGETABLES => 0.66m,
            Department.WOODIES => 0.66m,
            Department.HOLIDAY_LIVE_TREES => 0.66m,
            Department.BULBS_AND_TUBERS => 0.642m,
            Department.SEEDS_FLWR_AND_VEG => 0.562m,
            Department.GARDEN_SUPPLIES => 0.595m,
            Department.BAGGED_GOODS_GS => 0.562m,
            Department.PONDS_AND_SUPPLIES => 0.562m,
            Department.PATIO_LIVING => 0.64m,
            Department.CONTRIBUTIONS
                => throw new ArgumentException("GetMargin not allowed for Department 'Contributions'"),
            Department.CONCRETE_ALL => 0.61m,
            Department.BAGGED_GOODS_LS => 0.642m,
            Department.FASHION => 0.64m,
            Department.PROPANE => 0.6449m,
            Department.NATURE_AND_GIFT => 0.625m,
            Department.CARDS_AND_GIFT_WRAP => 0.63m,
            Department.SEASONAL_GIFT => 0.63m,
            Department.GIFT_CORP
                => throw new ArgumentException("GetMargin not allowed for Department 'Gift - Corp'"),
            Department.COOKIES_CANDY_AND_FOOD => 0.64m,
            Department.JEWELRY => 0.64m,
            Department.CHRISTMAS_ORNAMENTS => 0.63m,
            Department.CHRISTMAS_GREENS_AND_WREATHS => 0.61m,
            Department.CUT_CHRISTMAS_TREES => 0.622m,
            Department.PUMPKINS => 0.66m,
            _ => throw new ArgumentException($"Unrecognized Department {department}")
        };
    }
}
