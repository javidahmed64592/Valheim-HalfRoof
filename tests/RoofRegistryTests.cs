using System.Collections.Generic;
using System.IO;
using System.Linq;

using HalfRoof.Pieces;

using Newtonsoft.Json.Linq;

using Xunit;

namespace HalfRoof.Tests;

public class RoofRegistryTests
{
    public static TheoryData<string, int, string> SomeNames => new()
    {
        { "wood_roof_45", (int)RoofSize.HalfWidth, "half_width_wood_roof_45" },
        { "wood_roof_45", (int)RoofSize.HalfHeight, "half_height_wood_roof_45" },
        { "wood_roof_45", (int)RoofSize.Quarter, "quarter_wood_roof_45" },
        { "wood_roof_top", (int)RoofSize.HalfRidge, "half_wood_roof_top" },
        { "piece_grausten_roof_45_corner", (int)RoofSize.QuarterCorner, "quarter_grausten_roof_45_corner" },
    };

    [Fact]
    public void EveryRoofHasItsOwnNameThatNoSlipOnRoofRecognises()
    {
        Assert.Equal(RoofRegistry.All.Count, RoofRegistry.All.Select(roof => roof.Name).Distinct().Count());
        Assert.All(RoofRegistry.All, roof => Assert.Contains("roof", roof.Name));
    }

    /// <summary>Worlds are saved with these names, so a failure here means that players would lose their roofs.</summary>
    [Theory]
    [MemberData(nameof(SomeNames))]
    public void NamesStayTheSame(string source, int size, string name)
    {
        RoofDefinition roof = Assert.Single(RoofRegistry.All, roof => roof.Source == source && (int)roof.Size == size);

        Assert.Equal(name, roof.Name);
    }

    [Fact]
    public void EverySizeHasEnglishText()
    {
        using StreamReader reader = new(typeof(RoofRegistry).Assembly.GetManifestResourceStream("HalfRoof.Translations.English.json"));
        JObject english = JObject.Parse(reader.ReadToEnd());

        Assert.All(RoofRegistry.All, roof => Assert.Contains(roof.SizeToken.TrimStart('$'), (IDictionary<string, JToken>)english));
    }

    [Fact]
    public void RoofsAreCutInTheDirectionsTheyAreHalvedIn()
    {
        Assert.All(RoofRegistry.All, roof =>
        {
            Assert.Equal(roof.Size is RoofSize.HalfWidth or RoofSize.HalfRidge or RoofSize.Quarter, roof.Width != null);
            Assert.Equal(roof.Size is RoofSize.HalfHeight or RoofSize.Quarter, roof.Slope != null);
        });
    }

    [Fact]
    public void WidthCutsLieInTheRoof()
    {
        Assert.All(RoofRegistry.All.Where(roof => roof.Width != null), roof =>
        {
            Assert.InRange(roof.Width.Start, -1f, 1f);
            Assert.InRange(roof.Width.End, roof.Width.Start, 1f);
            Assert.InRange(roof.Width.SquashFor(2f), 0.7f, 1f);
        });
    }

    [Fact]
    public void ARoofThatNothingIsTakenOutOfIsSquashedToHalf()
    {
        Assert.Equal(0.5f, RoofCut.Nothing.SquashFor(2.236f), 3);
    }

    [Theory]
    [InlineData(2, 1, 1)]
    [InlineData(1, 1, 1)]
    [InlineData(5, 3, 2)]
    public void PriceIsTheShareRoundedUp(int full, int half, int quarter)
    {
        Assert.Equal(half, new RoofDefinition("a_roof", RoofSize.HalfHeight).Cost(full));
        Assert.Equal(quarter, new RoofDefinition("a_roof", RoofSize.Quarter).Cost(full));
        Assert.Equal(quarter, new RoofDefinition("a_roof", RoofSize.QuarterCorner).Cost(full));
    }
}
