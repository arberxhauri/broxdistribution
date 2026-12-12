namespace BroxDistribution.Seo
{
    /// <summary>
    /// Built-in copy for the editable pages. The admin can replace the heading, meta description
    /// and body of each one (Admin › Pages); anything left blank falls back to this.
    /// </summary>
    public sealed record PageCopy(
        string Key,
        string Path,
        string Title,
        string Heading,
        string Description,
        string BreadcrumbName,
        string Body);

    public static class DefaultPageCopy
    {
        public const string AboutKey = "about";
        public const string TuscanyKey = "regions/tuscany";

        public static readonly IReadOnlyList<string> ServiceSlugs = new[] { "horeca", "retail", "logistics" };

        public static string ServiceKey(string slug) => "services/" + slug;

        public static readonly PageCopy About = new(
            AboutKey,
            "/about",
            "About Brox Distribution | Italian Wine Distributor London",
            "About Brox Distribution",
            "Brox Distribution is a London-based trade wine distributor supplying Italian wines to restaurants, hotels and retailers across the UK.",
            "About",
            """
            Brox Distribution is a trade wine distributor based in London. We import and supply Italian wines,
            with a focus on Tuscany, to restaurants, hotels, cafés and independent retailers across the UK.

            ## What we do

            We work directly with a small number of producers, so we know each wine we sell and can talk about
            it with your team. Every account has one point of contact who handles your orders, pricing and
            deliveries.

            ## Who we work with

            - Restaurants and wine bars building or refreshing a list
            - Hotels that need a dependable house selection and a few standout bottles
            - Independent retailers looking for Italian wines that are not on every supermarket shelf

            ## How to start

            Open a trade account and tell us about your venue or shop. We will send pricing and suggest a
            selection that fits your customers.
            """);

        public static readonly IReadOnlyDictionary<string, PageCopy> Services = new Dictionary<string, PageCopy>
        {
            ["horeca"] = new(
                ServiceKey("horeca"),
                "/services/horeca",
                "Restaurant & Hotel Wine Supplier London | Brox",
                "Wine Supply for Restaurants, Hotels and Cafés",
                "Italian wine supply for restaurants, hotels and cafés in London and across the UK, with a dedicated account manager and trade pricing.",
                "HoReCa",
                """
                We supply Italian wines to restaurants, hotels and cafés in London and across the UK.

                ## A list that works for your venue

                Tell us about your menu, your guests and your price points. We suggest wines by the glass and by
                the bottle that suit your food and sell well, from easy house wines to Chianti Classico and Riserva.

                ## One account manager

                You deal with one person who knows your list, handles your orders and keeps you informed about
                new vintages and availability.

                ## Staff support

                We provide tasting notes and serving suggestions for every wine, so your team can recommend
                them with confidence.
                """),
            ["retail"] = new(
                ServiceKey("retail"),
                "/services/retail",
                "Wholesale Wine for Retailers UK | Brox Distribution",
                "Wholesale Italian Wine for Independent Retailers",
                "Wholesale Italian wines for independent wine shops and delis across the UK. Trade pricing, mixed cases and producer information for your shelves.",
                "Retail",
                """
                We supply independent wine shops, delis and farm shops across the UK with Italian wines at trade
                prices.

                ## Wines with a story

                Our producers are family estates, mostly in Tuscany. Each wine comes with producer and tasting
                information you can use on shelf talkers and in conversations with customers.

                ## Ordering

                Order by the case, with mixed cases available on request. Ask us for current pricing and
                availability.
                """),
            ["logistics"] = new(
                ServiceKey("logistics"),
                "/services/logistics",
                "Trade Wine Delivery London & UK | Brox Distribution",
                "Wine Delivery and Logistics Across the UK",
                "Trade wine delivery in London and across the UK. Wines are stored and handled with care and delivered on agreed days to your venue or shop.",
                "Logistics",
                """
                We deliver trade orders in London and across the UK.

                ## Careful handling

                Wine is stored and transported away from heat and light, and every case is checked before it
                leaves us.

                ## Delivery days that suit you

                We agree delivery days and times with you, so orders arrive when your team can receive them.

                ## Simple reordering

                Reorder by phone, email or through your account manager.
                """),
        };

        public static readonly PageCopy Tuscany = new(
            TuscanyKey,
            "/regions/tuscany",
            "Tuscan Wine Distributor UK | Chianti Wholesale | Brox",
            "Tuscan Wines for UK Trade",
            "Trade supply of Tuscan wines in the UK: Chianti, Chianti Classico, Chianti Riserva and Tuscan whites for restaurants, hotels and retailers.",
            "Tuscany",
            """
            Tuscany, in central Italy, is home to Chianti and Chianti Classico, made mainly from the Sangiovese
            grape. Its wines range from bright, cherry-scented reds for everyday drinking to structured Riserva
            wines aged for longer before release.

            We supply Tuscan wines from family producers to restaurants, hotels and retailers across the UK.
            """);

        /// <summary>Generic intro for a region without its own copy.</summary>
        public static string RegionIntro(string regionName) =>
            $"Wines from {regionName} in our trade portfolio, available to restaurants, hotels and retailers across the UK.";
    }
}
