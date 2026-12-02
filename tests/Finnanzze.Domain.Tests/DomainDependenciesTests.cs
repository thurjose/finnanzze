using System.Reflection;
using AwesomeAssertions;
using Xunit;

namespace Finnanzze.Domain.Tests;

public class DomainDependenciesTests
{
    [Fact]
    public void Domain_References_OnlyTheBaseClassLibrary()
    {
        var domain = Assembly.Load("Finnanzze.Domain");

        var references = domain.GetReferencedAssemblies().Select(assembly => assembly.Name);

        references.Should().OnlyContain(name => name!.StartsWith("System.", StringComparison.Ordinal));
    }
}
