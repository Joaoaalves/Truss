using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Truss.Application.Tests.Fakes;
using Xunit;

namespace Truss.Application.Tests
{
    public class TrussApplicationModuleTests
    {
        [Fact]
        public void AddTruss_WithoutAssemblies_Throws()
        {
            var services = new ServiceCollection();

            Assert.Throws<InvalidOperationException>(() => services.AddTruss(_ => { }));
        }

        [Fact]
        public void AddTruss_WhenRequestAlreadyHasAnotherHandler_Throws()
        {
            var services = new ServiceCollection();
            services.AddTransient<IRequestHandler<PingCommand, string>>(_ => new PingCommandHandler());

            var exception = Assert.Throws<InvalidOperationException>(
                () => services.AddTruss(options => options.AddAssembly<PingCommand>())
            );

            Assert.Contains(nameof(PingCommand), exception.Message);
        }

        [Fact]
        public async Task AddTruss_CalledTwice_RegistersEverythingOnce()
        {
            var services = new ServiceCollection();
            services.AddTruss(options => options.AddAssembly<PingCommand>());
            services.AddTruss(options => options.AddAssembly<PingCommand>());

            await using var provider = services.BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();

            Assert.Single(scope.ServiceProvider.GetServices<IPipelineBehavior<PingCommand, string>>());
            Assert.Equal(2, scope.ServiceProvider.GetServices<IValidator<PingCommand>>().Count());
            Assert.Single(scope.ServiceProvider.GetServices<IRequestHandler<PingCommand, string>>());
        }
    }
}
