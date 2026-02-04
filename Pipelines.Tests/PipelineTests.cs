using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Pipelines.Tests
{
    [TestClass]
    public class PipelineTests
    {
        private interface ICommand
        {
            public object TestObject { get; set; }
        }

        [TestMethod]
        public async Task ExecuteMultipleBehaviors()
        {
            var services = new ServiceCollection();
            services.AddPipelines(opts =>
            {
                opts.AddAssemblies(typeof(TestHandler).Assembly)
                    .AddOpenBehavior(typeof(CommandHandlerBehavior<>))
                    .AddOpenBehavior(typeof(TestHandlerBehavior<>))
                    .AddBehavior<GlobalBehavior>();
            });

            ServiceProvider provider = services.BuildServiceProvider();

            IPipeline pipeline = provider.GetRequiredService<IPipeline>();
            TestResponse response = await pipeline.Execute<CommandHandler, TestNoInterfaceRequest, TestResponse>(new TestNoInterfaceRequest { Value = "r" });

            // Expected flow: global pipes from Pipeline ctor (X) then registered global (B then A), then handler pipelines (2 then 1), then handler
            // But implementation reverses each array and aggregates, so execution order is: constructor globals reversed (X), registered globals reversed (B,A) reversed? Need to assert final produced string

            StringAssert.Equals(response.Value, "r:gp:hp1:hp2:handled:hpout2:hpout1:gpout");
        }

        [TestMethod]
        public async Task ExecuteMultipleBehaviorsNoRequest()
        {
            var services = new ServiceCollection();
            services.AddPipelines(opts =>
            {
                opts.AddAssemblies(typeof(TestHandler).Assembly)
                    .AddOpenBehavior(typeof(CommandHandlerBehavior<>))
                    .AddOpenBehavior(typeof(TestHandlerBehavior<>))
                    .AddBehavior<GlobalBehavior>();
            });

            ServiceProvider provider = services.BuildServiceProvider();

            IPipeline pipeline = provider.GetRequiredService<IPipeline>();
            TestResponse response = await pipeline.Execute<NoRequestHandler, TestResponse>();

            // Expected flow: global pipes from Pipeline ctor (X) then registered global (B then A), then handler pipelines (2 then 1), then handler
            // But implementation reverses each array and aggregates, so execution order is: constructor globals reversed (X), registered globals reversed (B,A) reversed? Need to assert final produced string

            StringAssert.Equals(response.Value, "norequest:handled:gpout");
        }

        [TestMethod]
        public async Task ExecuteNoBehaviors()
        {
            var services = new ServiceCollection();
            services.AddPipelines(opts =>
            {
                opts.AddAssemblies(typeof(TestHandler).Assembly);
            });
            ServiceProvider provider = services.BuildServiceProvider();

            // Pipeline will be resolved from DI and global pipelines list will be empty
            IPipeline pipeline = provider.GetRequiredService<IPipeline>();
            TestResponse response = await pipeline.Execute<TestHandler, TestNoInterfaceRequest, TestResponse>(new TestNoInterfaceRequest { Value = "r" });

            Assert.AreEqual("r:handled", response.Value);
        }

        private class CommandHandler : IHandler<TestNoInterfaceRequest, TestResponse>, ICommand
        {
            public object TestObject { get; set; }

            public Task<TestResponse> Handle(TestNoInterfaceRequest request, CancellationToken cancellationToken = default)
            {
                if (TestObject == null) throw new ArgumentNullException(nameof(TestObject));
                return Task.FromResult(new TestResponse { Value = request.Value + ":handled" });
            }
        }

        private class CommandHandlerBehavior<TBaseType> : IBehavior<TBaseType>
            where TBaseType : ICommand
        {
            public Task<TResponse> Execute<TRequest, TResponse>(TRequest request, TBaseType handler, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default)
            {
                handler.TestObject = new object();
                return next(request, cancellationToken);
            }
        }

        private class GlobalBehavior : IBehavior
        {
            public GlobalBehavior()
            { }

            public async Task<TResponse> Execute<TRequest, TResponse>(TRequest request, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default)
            {
                if (request is TestNoInterfaceRequest r)
                {
                    r.Value += ":gp";
                }

                TResponse resp = await next(request, CancellationToken.None);
                dynamic s = resp; s.Value += ":gpout";
                return resp;
            }
        }

        private class HandlerPipeline1 : IBehavior<TestHandler, TestNoInterfaceRequest, TestResponse>
        {
            private readonly string _suffix = "1";

            public HandlerPipeline1()
            {
            }

            public async Task<TestResponse> Execute(TestNoInterfaceRequest request, TestHandler handler, Func<TestNoInterfaceRequest, CancellationToken, Task<TestResponse>> next, CancellationToken cancellationToken = default)
            {
                request.Value += ":hp" + _suffix;
                TestResponse resp = await next(request, cancellationToken);
                resp.Value += ":hpout" + _suffix;
                return resp;
            }
        }

        private class HandlerPipeline2 : IBehavior<TestHandler, TestNoInterfaceRequest, TestResponse>
        {
            private readonly string _suffix = "2";

            public HandlerPipeline2()
            {
            }

            public async Task<TestResponse> Execute(TestNoInterfaceRequest request, TestHandler handler, Func<TestNoInterfaceRequest, CancellationToken, Task<TestResponse>> next, CancellationToken cancellationToken = default)
            {
                request.Value += ":hp" + _suffix;
                TestResponse resp = await next(request, cancellationToken);
                resp.Value += ":hpout" + _suffix;
                return resp;
            }
        }

        private class NoRequestHandler : IHandler<TestResponse>, ICommand
        {
            public object TestObject { get; set; }

            public Task<TestResponse> Handle(CancellationToken cancellationToken = default)
            {
                if (TestObject == null) throw new ArgumentNullException(nameof(TestObject));
                return Task.FromResult(new TestResponse { Value = "norequest:handled" });
            }
        }

        private class TestHandler : IHandler<TestNoInterfaceRequest, TestResponse>
        {
            public Task<TestResponse> Handle(TestNoInterfaceRequest request, CancellationToken cancellationToken = default)
            {
                return Task.FromResult(new TestResponse { Value = request.Value + ":handled" });
            }
        }

        private class TestHandlerBehavior<TBaseType> : IBehavior<TBaseType>
                    where TBaseType : TestHandler
        {
            public Task<TResponse> Execute<TRequest, TResponse>(TRequest request, TBaseType handler, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default)
            {
                return next(request, cancellationToken);
            }
        }

        private class TestNoInterfaceRequest
        {
            public string Value { get; set; }
        }

        private class TestResponse
        {
            public string Value { get; set; }
        }
    }
}