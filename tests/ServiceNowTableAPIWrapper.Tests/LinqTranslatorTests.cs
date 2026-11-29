namespace Blacus.ServiceNowTableAPIWrapper.Tests;

using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using Blacus.ServiceNowTableAPIWrapper.Abstractions;
using Blacus.ServiceNowTableAPIWrapper.Authentication;
using Blacus.ServiceNowTableAPIWrapper.Linq;
using Blacus.ServiceNowTableAPIWrapper.Linq.Internal;
using Blacus.ServiceNowTableAPIWrapper.Models;
using Blacus.ServiceNowTableAPIWrapper.Stateless;
using Xunit;

public sealed class LinqTranslatorTests
{
    [Fact]
    public void Translate_BasicEqualityAndInequality()
    {
        ServiceNowResult<string> r1 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => x.ShortDescription == "VPN Issue");
        Assert.True(r1.IsSuccess);
        Assert.Equal("short_description=VPN Issue", r1.Value);

        ServiceNowResult<string> r2 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => x.ShortDescription != "VPN Issue");
        Assert.True(r2.IsSuccess);
        Assert.Equal("short_description!=VPN Issue", r2.Value);
    }

    [Fact]
    public void Translate_NullAndEmptyChecks()
    {
        ServiceNowResult<string> r1 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => x.ShortDescription == null);
        Assert.True(r1.IsSuccess);
        Assert.Equal("short_descriptionISEMPTY", r1.Value);

        ServiceNowResult<string> r2 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => x.ShortDescription != null);
        Assert.True(r2.IsSuccess);
        Assert.Equal("short_descriptionISNOTEMPTY", r2.Value);

        ServiceNowResult<string> r3 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => string.IsNullOrEmpty(x.ShortDescription));
        Assert.True(r3.IsSuccess);
        Assert.Equal("short_descriptionISEMPTY", r3.Value);

        ServiceNowResult<string> r4 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => !string.IsNullOrEmpty(x.ShortDescription));
        Assert.True(r4.IsSuccess);
        Assert.Equal("short_descriptionISNOTEMPTY", r4.Value);
    }

    [Fact]
    public void Translate_BooleanProperties()
    {
        ServiceNowResult<string> r1 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => x.Active);
        Assert.True(r1.IsSuccess);
        Assert.Equal("active=true", r1.Value);

        ServiceNowResult<string> r2 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => !x.Active);
        Assert.True(r2.IsSuccess);
        Assert.Equal("active=false", r2.Value);

        ServiceNowResult<string> r3 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => x.Active == true);
        Assert.True(r3.IsSuccess);
        Assert.Equal("active=true", r3.Value);
    }

    [Fact]
    public void Translate_RelationalComparisons()
    {
        ServiceNowResult<string> r1 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => x.Priority < 3);
        Assert.True(r1.IsSuccess);
        Assert.Equal("priority<3", r1.Value);

        ServiceNowResult<string> r2 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => x.Priority >= 1);
        Assert.True(r2.IsSuccess);
        Assert.Equal("priority>=1", r2.Value);
    }

    [Fact]
    public void Translate_StringMethods()
    {
        ServiceNowResult<string> r1 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => x.ShortDescription!.Contains("VPN"));
        Assert.True(r1.IsSuccess);
        Assert.Equal("short_descriptionLIKEVPN", r1.Value);

        ServiceNowResult<string> r2 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => !x.ShortDescription!.Contains("VPN"));
        Assert.True(r2.IsSuccess);
        Assert.Equal("short_descriptionNOT LIKEVPN", r2.Value);

        ServiceNowResult<string> r3 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => x.Number!.StartsWith("INC"));
        Assert.True(r3.IsSuccess);
        Assert.Equal("numberSTARTSWITHINC", r3.Value);

        ServiceNowResult<string> r4 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => x.Number!.EndsWith("99"));
        Assert.True(r4.IsSuccess);
        Assert.Equal("numberENDSWITH99", r4.Value);
    }

    [Fact]
    public void Translate_SetContainment()
    {
        var targetIds = new List<string> { "id1", "id2", "id3" };
        ServiceNowResult<string> r1 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => targetIds.Contains(x.SysId!));
        Assert.True(r1.IsSuccess);
        Assert.Equal("sys_idINid1,id2,id3", r1.Value);

        ServiceNowResult<string> r2 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => !targetIds.Contains(x.SysId!));
        Assert.True(r2.IsSuccess);
        Assert.Equal("sys_idNOT INid1,id2,id3", r2.Value);
    }

    [Fact]
    public void Translate_EscapesCaretLiterals()
    {
        string textWithCaret = "Password^Reset";
        ServiceNowResult<string> r = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => x.ShortDescription == textWithCaret);
        Assert.True(r.IsSuccess);
        Assert.Equal("short_description=Password^^Reset", r.Value);
    }

    [Fact]
    public void Translate_DotWalkingOnReferenceLink()
    {
        ServiceNowResult<string> r1 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => x.Caller!.Value == "user_123");
        Assert.True(r1.IsSuccess);
        Assert.Equal("caller_id=user_123", r1.Value);

        ServiceNowResult<string> r2 = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(x => x.Caller!.Record!.Email == "dev@acme.com");
        Assert.True(r2.IsSuccess);
        Assert.Equal("caller_id.email=dev@acme.com", r2.Value);
    }

    [Fact]
    public void Translate_CompoundOrRewrittenToNewQuery()
    {
        // (a && b) || (c && d) -> a^b^NQc^d
        ServiceNowResult<string> r = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(
            x => (x.Active && x.Priority == 1) || (!x.Active && x.Priority == 5));

        Assert.True(r.IsSuccess);
        Assert.Equal("active=true^priority=1^NQactive=false^priority=5", r.Value);
    }

    [Fact]
    public void DynamicQuery_TranslatesServiceNowRowFields()
    {
        ServiceNowResult<string> r = ServiceNowExpressionTranslator.TranslateDynamicFilter(
            row => row.Field<string>("u_status") == "Pending" && row.Field<bool>("active"));

        Assert.True(r.IsSuccess);
        Assert.Equal("u_status=Pending^active=true", r.Value);
    }

    [Fact]
    public void UntranslatableExpression_ReturnsUnsupportedQueryExpressionErrorWithoutThrowing()
    {
        // Math.Abs is not translatable to sysparm_query
        ServiceNowResult<string> r = ServiceNowExpressionTranslator.TranslateFilter<TestIncident>(
            x => Math.Abs(x.Priority ?? 0) == 1);

        Assert.False(r.IsSuccess);
        Assert.Equal(ServiceNowErrorKind.UnsupportedQueryExpression, r.Error?.Kind);
    }

    [Fact]
    public void Queryable_ToRequestOptions_CapturesTranslationErrors()
    {
        var connection = new ServiceNowConnection(new Uri("https://test.service-now.com"), new BasicCredentialProvider("admin", "secret"));
        var client = new ServiceNowStatelessClient(new System.Net.Http.HttpClient());
        IServiceNowQueryable<TestIncident> queryable = client.Query<TestIncident>(connection);

        // Chain untranslatable expression
        queryable = queryable.Where(x => Math.Abs(x.Priority ?? 0) == 1);

        ServiceNowResult<TableRequestOptions> optionsResult = queryable.ToRequestOptions();
        Assert.False(optionsResult.IsSuccess);
        Assert.Equal(ServiceNowErrorKind.UnsupportedQueryExpression, optionsResult.Error?.Kind);
    }
}
