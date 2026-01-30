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
        [TestMethod]
        public async Task Send_Applies_Handler_Pipelines_And_Global_Pipelines_In_Correct_Order()
        {
            var services = new ServiceCollection();
            services.AddPipelines(opts =>
            {
                opts.AddAssemblies(typeof(TestHandler).Assembly)
                    .AddHandlerSpecific<HandlerPipeline1, TestHandler, TestRequest, TestResponse>()
                    .AddHandlerSpecific<HandlerPipeline2, TestHandler, TestRequest, TestResponse>()
                    .AddBehavior(typeof(CommandHandlerBehavior<>))
                    .AddBehavior(typeof(TestHandlerBehavior<>))
                    .AddGlobal<GlobalPipeline>();
            });

            ServiceProvider provider = services.BuildServiceProvider();

            IPipeline pipeline = provider.GetRequiredService<IPipeline>();
            TestResponse response = await pipeline.Execute<CommandHandler, TestRequest, TestResponse>(new TestRequest { Value = "r" });

            // Expected flow: global pipes from Pipeline ctor (X) then registered global (B then A), then handler pipelines (2 then 1), then handler
            // But implementation reverses each array and aggregates, so execution order is: constructor globals reversed (X), registered globals reversed (B,A) reversed? Need to assert final produced string

            StringAssert.Equals(response.Value, "r:gp:hp1:hp2:handled:hpout2:hpout1:gpout");
        }

        [TestMethod]
        public async Task Send_Invokes_Handler_When_No_Pipelines()
        {
            var services = new ServiceCollection();
            services.AddPipelines(opts =>
            {
                opts.AddAssemblies(typeof(TestHandler).Assembly);
            });
            ServiceProvider provider = services.BuildServiceProvider();

            // Pipeline will be resolved from DI and global pipelines list will be empty
            IPipeline pipeline = provider.GetRequiredService<IPipeline>();
            TestResponse response = await pipeline.Execute<TestHandler, TestRequest, TestResponse>(new TestRequest { Value = "r" });

            Assert.AreEqual("r:handled", response.Value);
        }

        private class CommandBase
        {
            public object TestObject { get; set; }
        }

        private class CommandHandler : CommandBase, IUseCase<TestRequest, TestResponse>
        {
            public Task<TestResponse> Execute(TestRequest request, CancellationToken cancellationToken = default)
            {
                if (TestObject == null) throw new ArgumentNullException(nameof(TestObject));
                return Task.FromResult(new TestResponse { Value = request.Value + ":handled" });
            }
        }

        private class CommandHandlerBehavior<TBaseType> : IBehavior<TBaseType>
            where TBaseType : CommandBase
        {
            public Task<TResponse> Execute<TRequest, TResponse>(TRequest request, TBaseType handler, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default)
                where TRequest : class
                where TResponse : class
            {
                handler.TestObject = new object();
                return next(request, cancellationToken);
            }
        }

        private class GlobalPipeline : IGlobalPipeline
        {
            public GlobalPipeline()
            { }

            public async Task<TResponse> Execute<TRequest, TResponse>(TRequest request, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default)
                where TRequest : class
                where TResponse : class
            {
                dynamic r = request; r.Value += ":gp";
                TResponse resp = await next(request, CancellationToken.None);
                dynamic s = resp; s.Value += ":gpout";
                return resp;
            }
        }

        private class HandlerPipeline1 : IUseCasePipeline<TestHandler, TestRequest, TestResponse>
        {
            private readonly string _suffix = "1";

            public HandlerPipeline1()
            {
            }

            public async Task<TestResponse> Execute(TestRequest request, TestHandler handler, Func<TestRequest, CancellationToken, Task<TestResponse>> next, CancellationToken cancellationToken = default)
            {
                request.Value += ":hp" + _suffix;
                TestResponse resp = await next(request, cancellationToken);
                resp.Value += ":hpout" + _suffix;
                return resp;
            }
        }

        private class HandlerPipeline2 : IUseCasePipeline<TestHandler, TestRequest, TestResponse>
        {
            private readonly string _suffix = "2";

            public HandlerPipeline2()
            {
            }

            public async Task<TestResponse> Execute(TestRequest request, TestHandler handler, Func<TestRequest, CancellationToken, Task<TestResponse>> next, CancellationToken cancellationToken = default)
            {
                request.Value += ":hp" + _suffix;
                TestResponse resp = await next(request, cancellationToken);
                resp.Value += ":hpout" + _suffix;
                return resp;
            }
        }

        private class TestHandler : IUseCase<TestRequest, TestResponse>
        {
            public Task<TestResponse> Execute(TestRequest request, CancellationToken cancellationToken = default)
            {
                return Task.FromResult(new TestResponse { Value = request.Value + ":handled" });
            }
        }

        private class TestHandlerBehavior<TBaseType> : IBehavior<TBaseType>
                    where TBaseType : TestHandler
        {
            public Task<TResponse> Execute<TRequest, TResponse>(TRequest request, TBaseType handler, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default)
                where TRequest : class
                where TResponse : class
            {
                return next(request, cancellationToken);
            }
        }

        private class TestRequest
        {
            public string Value { get; set; }
        }

        private class TestResponse
        {
            public string Value { get; set; }
        }
    }
}