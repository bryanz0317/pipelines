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
        private interface IScopedHandler
        {
            public object TestObject { get; set; }
        }

        [TestMethod]
        public async Task ExecuteNoBehaviors()
        {
            var services = new ServiceCollection();
            services.AddPipelines(opts =>
            {
                opts.AddAssemblies(typeof(HandlerTest).Assembly);
            });
            ServiceProvider provider = services.BuildServiceProvider();

            IPipeline pipeline = provider.GetRequiredService<IPipeline>();
            ResponseTest response = await pipeline.Execute<HandlerTest, RequestTest, ResponseTest>(new RequestTest { Value = "r" });

            Assert.AreEqual("r:handled", response.Value);
        }

        [TestMethod]
        public async Task ExecuteNoRequest()
        {
            ServiceProvider provider = CreateServiceProvider();

            IPipeline pipeline = provider.GetRequiredService<IPipeline>();
            ResponseTest response = await pipeline.Execute<HandlerNoRequest, ResponseTest>();

            Assert.AreEqual(response.Value, ":handled:gbout");
        }

        [TestMethod]
        public async Task ExecuteNoRequestNoResponse()
        {
            ServiceProvider provider = CreateServiceProvider();
            IPipeline pipeline = provider.GetRequiredService<IPipeline>();

            await pipeline.Execute<HandlerNoRequestNoResponse>();
            Assert.IsTrue(true);
        }

        [TestMethod]
        public async Task ExecuteNoResponse()
        {
            ServiceProvider provider = CreateServiceProvider();
            IPipeline pipeline = provider.GetRequiredService<IPipeline>();
            var request = new RequestTest { Value = "r" };
            await pipeline.Execute<HandlerNoResponse, RequestTest>(request);
            Assert.AreEqual(request.Value, "r:gb:handled:gbout");
        }

        [TestMethod]
        public async Task ExecuteScoped()
        {
            ServiceProvider provider = CreateServiceProvider();

            IPipeline pipeline = provider.GetRequiredService<IPipeline>();
            ResponseTest response = await pipeline.Execute<HandlerScoped, RequestTest, ResponseTest>(new RequestTest { Value = "r" });

            Assert.AreEqual(response.Value, "r:gb:sb:handled:sbout:gbout");
        }

        private static ServiceProvider CreateServiceProvider()
        {
            var services = new ServiceCollection();
            services.AddPipelines(opts =>
            {
                opts.AddAssemblies(typeof(HandlerTest).Assembly)
                    .AddBehavior<BehaviorGlobal>()
                    .AddOpenBehavior(typeof(BehaviorScopedHandler<>))
                    .AddOpenBehavior(typeof(BehaviorTestHandler<>));
            });

            ServiceProvider provider = services.BuildServiceProvider();
            return provider;
        }

        private class BehaviorGlobal : IBehavior
        {
            public BehaviorGlobal()
            { }

            public async Task<TResponse> Execute<TRequest, TResponse>(TRequest request, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default)
            {
                if (request is RequestTest r)
                {
                    r.Value += ":gb";
                }

                TResponse resp = await next(request, CancellationToken.None);

                if (resp is EmptyResult && request is RequestTest req)
                {
                    req.Value += ":gbout";
                }
                else if (!(resp is EmptyResult))
                {
                    dynamic s = resp; s.Value += ":gbout";
                }
                return resp;
            }
        }

        private class BehaviorScopedHandler<TBaseType> : IBehavior<TBaseType>
                                    where TBaseType : IScopedHandler
        {
            public async Task<TResponse> Execute<TRequest, TResponse>(TRequest request, TBaseType handler, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default)
            {
                if (!(request is RequestTest)) throw new ArgumentException("Request is not of expected type");

                var requestTest = request as RequestTest;

                requestTest.Value += ":sb";

                handler.TestObject = new object();
                TResponse response = await next(request, cancellationToken);

                dynamic s = response; s.Value += ":sbout";

                return response;
            }
        }

        private class BehaviorTestHandler<TBaseType> : IBehavior<TBaseType>
                    where TBaseType : HandlerTest
        {
            public async Task<TResponse> Execute<TRequest, TResponse>(TRequest request, TBaseType handler, Func<TRequest, CancellationToken, Task<TResponse>> next, CancellationToken cancellationToken = default)
            {
                if (!(handler is HandlerTest)) throw new ArgumentException("Handler is not of expected type");
                var r = request as RequestTest;
                r.Value += ":thb";

                TResponse response = await next(request, cancellationToken);

                dynamic s = response; s.Value += ":thbout";

                return response;
            }
        }

        private class HandlerNoRequest : IHandler<ResponseTest>
        {
            public Task<ResponseTest> Handle(CancellationToken cancellationToken = default)
            {
                return Task.FromResult(new ResponseTest { Value = ":handled" });
            }
        }

        private class HandlerNoRequestNoResponse : IHandler<EmptyResult>
        {
            public string Value { get; set; }

            public Task<EmptyResult> Handle(CancellationToken cancellationToken = default)
            {
                Value = ":handled";
                return Task.FromResult(EmptyResult.Value);
            }
        }

        private class HandlerNoResponse : IHandler<RequestTest, EmptyResult>
        {
            public Task<EmptyResult> Handle(RequestTest request, CancellationToken cancellationToken = default)
            {
                request.Value += ":handled";
                return Task.FromResult(EmptyResult.Value);
            }
        }

        private class HandlerScoped : IHandler<RequestTest, ResponseTest>, IScopedHandler
        {
            public object TestObject { get; set; }

            public Task<ResponseTest> Handle(RequestTest request, CancellationToken cancellationToken = default)
            {
                if (TestObject == null) throw new ArgumentNullException(nameof(TestObject));
                return Task.FromResult(new ResponseTest { Value = request.Value + ":handled" });
            }
        }

        private class HandlerTest : IHandler<RequestTest, ResponseTest>
        {
            public Task<ResponseTest> Handle(RequestTest request, CancellationToken cancellationToken = default)
            {
                return Task.FromResult(new ResponseTest { Value = request.Value + ":handled" });
            }
        }

        private class RequestTest
        {
            public string Value { get; set; }
        }

        private class ResponseTest
        {
            public string Value { get; set; }
        }
    }
}