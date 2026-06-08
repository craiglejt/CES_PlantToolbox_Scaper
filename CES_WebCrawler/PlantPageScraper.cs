using HtmlAgilityPack;

namespace CES_WebCrawler;

internal static class PlantPageScraper
{
    public static PlantPage Scrape(string url)
    {
        HtmlDocument page = new HtmlWeb().Load(url);
        HtmlNode bricksNode = GetBricksNode(page);

        var pp = new PlantPage
        {
            PlantName = url.TrimEnd('/').Split('/').Last(),
            SourceURL = new Uri(url)
        };

        foreach (var (categoryName, entries) in GetBricks(bricksNode))
        {
            var pdc = new PlantDetailCategory { CategoryName = categoryName };
            foreach (var (attrName, values) in entries)
            {
                pdc.CategoryEntries.Add(new PlantDetailEntry
                {
                    AttributeName = attrName,
                    AttributeValues = values
                });
            }
            pp.PlantDetails.Add(pdc);
        }

        return pp;
    }

    private static HtmlNode GetBricksNode(HtmlDocument doc)
    {
        var divs = doc.DocumentNode.SelectNodes("//div");
        HtmlNode? bricksNode = divs?.FirstOrDefault(x => x.HasClass("bricks"));
        if (bricksNode == null)
            throw new InvalidOperationException(
                "No 'bricks' container found on this page. The URL may not be a valid CES plant page.");
        return bricksNode;
    }

    private static Dictionary<string, Dictionary<string, List<string>>> GetBricks(HtmlNode bricksNode)
    {
        var result = new Dictionary<string, Dictionary<string, List<string>>>();

        foreach (HtmlNode brickNode in bricksNode.ChildNodes.Where(x => x.Name == "ul"))
        {
            HtmlNode? li = brickNode.ChildNodes.FirstOrDefault(x => x.Name == "li");
            HtmlNode? dl = li?.ChildNodes.FirstOrDefault(x => x.Name == "dl");
            if (dl == null) continue;

            string categoryName = "";
            string currentEntry = "";
            var entries = new Dictionary<string, List<string>>();

            foreach (HtmlNode node in dl.ChildNodes)
            {
                switch (node.Name)
                {
                    case "span":
                        categoryName = Helpers.CleanupString(node.InnerText);
                        break;
                    case "dt":
                        currentEntry = Helpers.CleanupString(node.InnerText);
                        if (!entries.ContainsKey(currentEntry))
                            entries[currentEntry] = new List<string>();
                        break;
                    case "dd":
                        if (!string.IsNullOrEmpty(currentEntry))
                            entries[currentEntry].Add(Helpers.CleanupString(node.InnerText));
                        break;
                }
            }

            if (!result.ContainsKey(categoryName))
                result[categoryName] = entries;
        }

        return result;
    }
}
