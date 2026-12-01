
using System.Linq;
using System.Reflection;
using NetArchTest.Rules;
using Xunit;

namespace BookShop.Orders.Application.Tests.Architecture;

public class CleanArchitectureGuardTests
{
    private const string DomainNamespace = "BookShop.Orders.Domain";
    private const string ApplicationNamespace = "BookShop.Orders.Application";
    private const string InfrastructureNamespace = "BookShop.Orders.Infrastructure";
    private const string PresentationNamespace = "BookShop.Orders.Presentation";

    [Fact]
    public void Domain_ShouldNotDependOnOtherLayersOrOrm()
    {
        var result = Types.InAssembly(
                typeof(BookShop.Orders.Domain.Aggregates.Order).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                ApplicationNamespace,
                InfrastructureNamespace,
                PresentationNamespace,
                "Microsoft.EntityFrameworkCore",
                "Microsoft.EntityFrameworkCore.Relational")
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            "Domain must not depend on Application, Infrastructure, Presentation or ORM.");
    }

    [Fact]
public void DomainTypes_ShouldNotHavePublicSetters()
{
    var types = Types.InAssembly(
            typeof(BookShop.Orders.Domain.Aggregates.Order).Assembly)
        .GetTypes()
        .Where(type =>
            type.Namespace != null &&
            (type.Namespace.Contains(".Aggregates") ||
             type.Namespace.Contains(".Entities") ||
             type.Namespace.Contains(".ValueObjects") ||
             type.Namespace.Contains(".Shared")) &&
            (type.IsClass || type.IsValueType) &&
            !type.IsAbstract);

    var violations = types
        .SelectMany(type => type.GetProperties()
            .Where(property => property.SetMethod?.IsPublic == true)
            .Select(property => $"{type.FullName}.{property.Name}"))
        .ToArray();

    Assert.True(
        violations.Length == 0,
        "Public setters found in Domain entities, aggregates or value objects: " +
        string.Join(", ", violations));
}

    [Fact]
    public void DomainExceptions_ShouldInheritDomainException()
    {
        var domainException =
            typeof(BookShop.Orders.Domain.Exceptions.DomainException);

        var exceptionTypes = Types.InAssembly(domainException.Assembly)
            .That()
            .ResideInNamespace($"{DomainNamespace}.Exceptions")
            .And()
            .AreClasses()
            .GetTypes();

        var violations = exceptionTypes
            .Where(type =>
                type != domainException &&
                !domainException.IsAssignableFrom(type))
            .Select(type => type.FullName)
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void InfrastructureTypes_ShouldNotBePublic()
    {
        var assembly = Assembly.Load("BookShop.Orders.Infrastructure");

        var violations = assembly.GetTypes()
            .Where(type =>
                type.Namespace != null &&
                (type.Namespace.Contains(".Repositories") ||
                type.Namespace.Contains(".Acl") ||
                type.Name.EndsWith("DbContext")))
            .Where(type => type.IsPublic)
            .Select(type => type.FullName)
            .ToArray();

        Assert.True(
            violations.Length == 0,
            "Infrastructure implementation types must not be public: " +
            string.Join(", ", violations));
    }

    [Fact]
    public void DomainAndApplication_ShouldNotContainForeignDtos()
    {
        var domainAssembly =
            typeof(BookShop.Orders.Domain.Aggregates.Order).Assembly;

        var applicationAssembly =
            Assembly.Load("BookShop.Orders.Application");

        var violations = new[]
            {
                domainAssembly,
                applicationAssembly
            }
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type =>
                type.Name.EndsWith("_DTO") ||
                type.Name.EndsWith("Dto"))
            .Select(type => type.FullName)
            .ToArray();

        Assert.Empty(violations);
    }
}
