using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.Text;

namespace LibInventoryImport
{
    public static class Markup
    {
        public static decimal CalculateMarkup(decimal LST_COST, Department department)
        {
            decimal margin = GetMargin(department);

            decimal quotient = (100 * LST_COST) / (100 - margin);
            decimal remainder = (100 * LST_COST) % (100 - margin);

            decimal skip = quotient + ((remainder != 0) ? 1 : 0);
            if (skip != 0)
            {
                skip -= 0.01m;
            };

            return skip;
        }

        public static decimal GetMargin(Department department) => department switch
        {
            Department.CUT_FLOWERS => 65.2m,
            Department.RIBBONS_AND_BOWS => 59.0m,
            Department.DESIGN_CUT => 59.0m,
            Department.HOLIDAY_SILK => 64.2m,
            Department.DRIED_AND_SILK => 64.7m,
            Department.CANDLES => 64.2m,
            Department.BALLOONS => 64.7m,
            Department.GREEN_HOUSEPLANTS => 69.5m,
            Department.BLOOM_HOUSEPLANTS => 69.5m,
            Department.POTTED_BULBS_HP => 69.5m,
            Department.POTTERY_INSIDE_AND_OUTSIDE => 60.32m,
            Department.BEDDING_PLANTS => 66.0m,
            Department.PERENNIALS => 69.27m,
            Department.VEGETABLES => 66.0m,
            Department.WOODIES => 66.0m,
            Department.HOLIDAY_LIVE_TREES => 66.0m,
            Department.BULBS_AND_TUBERS => 64.2m,
            Department.SEEDS_FLWR_AND_VEG => 56.2m,
            Department.GARDEN_SUPPLIES => 59.5m,
            Department.BAGGED_GOODS_GS => 56.2m,
            Department.PONDS_AND_SUPPLIES => 56.2m,
            Department.PATIO_LIVING => 64.0m,
            Department.CONTRIBUTIONS
                => throw new ArgumentException("GetMargin not allowed for Department 'Contributions'"),
            Department.CONCRETE_ALL => 61.0m,
            Department.BAGGED_GOODS_LS => 64.2m,
            Department.FASHION => 64.0m,
            Department.PROPANE => 64.49m,
            Department.NATURE_AND_GIFT => 62.5m,
            Department.CARDS_AND_GIFT_WRAP => 63.0m,
            Department.SEASONAL_GIFT => 63.0m,
            Department.GIFT_CORP
                => throw new ArgumentException("GetMargin not allowed for Department 'Gift - Corp'"),
            Department.COOKIES_CANDY_AND_FOOD => 64.0m,
            Department.JEWELRY => 64.0m,
            Department.CHRISTMAS_ORNAMENTS => 63.0m,
            Department.CHRISTMAS_GREENS_AND_WREATHS => 61.0m,
            Department.CUT_CHRISTMAS_TREES => 62.2m,
            Department.PUMPKINS => 66.0m,
            _ => throw new ArgumentException($"Unrecognized Department {department}")
        };
    }
}
