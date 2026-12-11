public class RootNamespaceTests
{
    [Fact]
    public void Add_should_add_numbers() => Assert.Equal(2, RootNamespace.Add(1, 1));
    [Fact]
    public void Sub_should_subtract_numbers() => Assert.Equal(4, RootNamespace.Sub(7, 3));
    [Fact]
    public void Mul_should_multiply_numbers() => Assert.Equal(6, RootNamespace.Mul(2, 3));
}