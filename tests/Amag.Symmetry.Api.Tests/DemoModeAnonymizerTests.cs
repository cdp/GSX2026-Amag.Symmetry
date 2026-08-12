using System.Text.Json.Nodes;
using Amag.Symmetry.Api.DemoMode;
using Xunit;

namespace Amag.Symmetry.Api.Tests;

public class DemoModeAnonymizerTests
{
    [Fact]
    public void Scrub_ReplacesFirstAndLastName()
    {
        var anonymizer = new DemoModeAnonymizer();
        var node = JsonNode.Parse("""{"firstName":"Aaron","lastName":"Smith"}""")!;

        anonymizer.Scrub(node);

        Assert.NotEqual("Aaron", node["firstName"]!.GetValue<string>());
        Assert.NotEqual("Smith", node["lastName"]!.GetValue<string>());
    }

    [Fact]
    public void Scrub_SameRealValue_AlwaysMapsToSameFakeValue()
    {
        var anonymizer = new DemoModeAnonymizer();
        var first = JsonNode.Parse("""{"firstName":"Aaron"}""")!;
        var second = JsonNode.Parse("""{"firstName":"Aaron"}""")!;

        anonymizer.Scrub(first);
        anonymizer.Scrub(second);

        Assert.Equal(first["firstName"]!.GetValue<string>(), second["firstName"]!.GetValue<string>());
    }

    [Fact]
    public void Scrub_HandlesNestedObjectsAndArrays()
    {
        var anonymizer = new DemoModeAnonymizer();
        var node = JsonNode.Parse("""
            [{"who":{"firstName":"Aaron","lastName":"Smith"}}]
            """)!;

        anonymizer.Scrub(node);

        var who = node[0]!["who"]!;
        Assert.NotEqual("Aaron", who["firstName"]!.GetValue<string>());
        Assert.NotEqual("Smith", who["lastName"]!.GetValue<string>());
    }

    [Fact]
    public void Scrub_RootIsArray_IsHandled()
    {
        var anonymizer = new DemoModeAnonymizer();
        var node = JsonNode.Parse("""[{"firstName":"Aaron"},{"firstName":"Aaron"}]""")!;

        anonymizer.Scrub(node);

        Assert.Equal(node[0]!["firstName"]!.GetValue<string>(), node[1]!["firstName"]!.GetValue<string>());
    }

    [Fact]
    public void Scrub_CardNumberIntAndStringFields_StayConsistentWithEachOther()
    {
        var anonymizer = new DemoModeAnonymizer();
        var node = JsonNode.Parse("""{"cardNumber":20554158,"cardNumberString":"20554158"}""")!;

        anonymizer.Scrub(node);

        var fakeInt = node["cardNumber"]!.GetValue<int>();
        var fakeString = node["cardNumberString"]!.GetValue<string>();
        Assert.Equal(fakeInt.ToString(), fakeString);
        Assert.NotEqual(20554158, fakeInt);
    }

    [Fact]
    public void Scrub_EmbeddedCardNumberInText_MatchesSiblingCardNumberString()
    {
        var anonymizer = new DemoModeAnonymizer();
        var node = JsonNode.Parse("""{"cardNumberString":"20554158","what":"At Wrong Door [20554158]"}""")!;

        anonymizer.Scrub(node);

        var fakeCardNumber = node["cardNumberString"]!.GetValue<string>();
        var what = node["what"]!.GetValue<string>();
        Assert.Contains($"[{fakeCardNumber}]", what);
        Assert.DoesNotContain("20554158", what);
        Assert.StartsWith("At Wrong Door", what);
    }

    [Fact]
    public void Scrub_CompanyId_IsLeftUntouched_WhileCompanyDescriptionIsScrubbed()
    {
        var anonymizer = new DemoModeAnonymizer();
        var node = JsonNode.Parse("""{"companyID":67,"companyDescription":"4200 Example Blvd"}""")!;

        anonymizer.Scrub(node);

        Assert.Equal(67, node["companyID"]!.GetValue<int>());
        Assert.NotEqual("4200 Example Blvd", node["companyDescription"]!.GetValue<string>());
    }

    [Fact]
    public void Scrub_ImageFields_AreNulled()
    {
        var anonymizer = new DemoModeAnonymizer();
        var node = JsonNode.Parse("""{"faceImage":"c29tZWJhc2U2NA==","signatureImage":"c29tZWJhc2U2NA=="}""")!;

        anonymizer.Scrub(node);

        Assert.Null(node["faceImage"]);
        Assert.Null(node["signatureImage"]);
    }

    [Fact]
    public void Scrub_ManyDistinctCardNumbers_NeverCollide()
    {
        var anonymizer = new DemoModeAnonymizer();
        var fakes = new HashSet<string>();

        for (var i = 0; i < 200; i++)
        {
            var real = (10000000 + i).ToString();
            var node = JsonNode.Parse($$"""{"cardNumberString":"{{real}}"}""")!;
            anonymizer.Scrub(node);
            fakes.Add(node["cardNumberString"]!.GetValue<string>());
        }

        Assert.Equal(200, fakes.Count);
    }

    [Fact]
    public void Scrub_UnrelatedFields_AreLeftUntouched()
    {
        var anonymizer = new DemoModeAnonymizer();
        var node = JsonNode.Parse("""{"alarmID":123,"priority":5,"timeCodeDescription":"0000-2400 24/7"}""")!;

        anonymizer.Scrub(node);

        Assert.Equal(123, node["alarmID"]!.GetValue<int>());
        Assert.Equal(5, node["priority"]!.GetValue<int>());
        Assert.Equal("0000-2400 24/7", node["timeCodeDescription"]!.GetValue<string>());
    }
}
