# Pipelines

A lightweight, extensible pipeline library for .NET that implements the Handler and Behavior patterns for executing request/response operations with optional cross-cutting concerns.

## Features

- **Handler Pattern**: Define handlers for processing requests and returning responses
- **Behavior Pattern**: Apply global and handler-specific behaviors for cross-cutting concerns (logging, validation, caching, etc.)
- **Flexible Execution**: Support for handlers with requests, handlers without requests, and handlers with empty results
- **Async/Await Support**: Full async/await support with cancellation token support
- **Dependency Injection**: Seamless integration with Microsoft.Extensions.DependencyInjection
- **Multi-Target Support**: Works with .NET Framework 4.6.1, .NET Standard 2.1, and .NET Core 3.1+

## Installation

Add the Pipelines NuGet package to your project:

```bash
dotnet add package Pipelines
```

## Quick Start

### 1. Define a Request and Response

```csharp
public class GetUserRequest
{
    public int UserId { get; set; }
}

public class GetUserResponse
{
    public int Id { get; set; }
    public string Name { get; set; }
}
```

### 2. Implement a Handler

Create a handler by implementing `IHandler<TRequest, TResponse>`:

```csharp
public class GetUserHandler : IHandler<GetUserRequest, GetUserResponse>
{
    private readonly IUserRepository _repository;

    public GetUserHandler(IUserRepository repository)
    {
        _repository = repository;
    }

    public async Task<GetUserResponse> Handle(GetUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _repository.GetUserAsync(request.UserId, cancellationToken);
        
        return new GetUserResponse
        {
            Id = user.Id,
            Name = user.Name
        };
    }
}
```

### 3. Register the Pipeline and Handlers

In your dependency injection setup:

```csharp
var services = new ServiceCollection();

services.AddPipelines(options =>
{
    // Scan assemblies for handler implementations
    options.AddAssemblies(typeof(GetUserHandler).Assembly);
    
    // (Optional) Add global behaviors
    options.AddBehavior<LoggingBehavior>();
});

var serviceProvider = services.BuildServiceProvider();
```

### 4. Execute the Handler

```csharp
var pipeline = serviceProvider.GetRequiredService<IPipeline>();

var request = new GetUserRequest { UserId = 1 };
var response = await pipeline.Execute<GetUserHandler, GetUserRequest, GetUserResponse>(request);

Console.WriteLine($"User: {response.Name}");
```

## Core Concepts

### Handlers

The library supports four types of handlers:

#### 1. Handler with Request and Response

```csharp
public class MyHandler : IHandler<MyRequest, MyResponse>
{
    public async Task<MyResponse> Handle(MyRequest request, CancellationToken cancellationToken = default)
    {
        return new MyResponse { /* ... */ };
    }
}

// Execute
var response = await pipeline.Execute<MyHandler, MyRequest, MyResponse>(request);
```

#### 2. Handler without Request (Response Only)

```csharp
public class MyHandler : IHandler<MyResponse>
{
    public async Task<MyResponse> Handle(CancellationToken cancellationToken = default)
    {
        return new MyResponse { /* ... */ };
    }
}

// Execute
var response = await pipeline.Execute<MyHandler, MyResponse>();
```

#### 3. Handler with Request and Empty Result

```csharp
public class MyHandler : IHandler<MyRequest, EmptyResult>
{
    public async Task<EmptyResult> Handle(MyRequest request, CancellationToken cancellationToken = default)
    {
        // Process request without returning a meaningful response
        return EmptyResult.Value;
    }
}

// Execute
await pipeline.Execute<MyHandler, MyRequest>(request);
```

#### 4. Handler without Request or Response

```csharp
public class MyHandler : IHandler<EmptyResult>
{
    public async Task<EmptyResult> Handle(CancellationToken cancellationToken = default)
    {
        // Execute operation
        return EmptyResult.Value;
    }
}

// Execute
await pipeline.Execute<MyHandler>();
```

### Behaviors

Behaviors allow you to intercept and modify handler execution. They support two types:

#### Global Behavior

Applied to all handlers in the pipeline:

```csharp
public class LoggingBehavior : IBehavior
{
    private readonly ILogger<LoggingBehavior> _logger;

    public LoggingBehavior(ILogger<LoggingBehavior> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Execute<TRequest, TResponse>(
        TRequest request,
        Func<TRequest, CancellationToken, Task<TResponse>> next,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation($"Executing request: {typeof(TRequest).Name}");
        
        try
        {
            var response = await next(request, cancellationToken);
            _logger.LogInformation($"Request completed successfully");
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Request failed");
            throw;
        }
    }
}

// Register
services.AddPipelines(options =>
{
    options.AddAssemblies(typeof(MyHandler).Assembly);
    options.AddBehavior<LoggingBehavior>();
});
```

#### Handler-Specific Behavior

Applied to specific handler types:

```csharp
public class ValidationBehavior<THandler> : IBehavior<THandler>
    where THandler : IHandler<MyRequest, MyResponse>
{
    private readonly IValidator<MyRequest> _validator;

    public ValidationBehavior(IValidator<MyRequest> validator)
    {
        _validator = validator;
    }

    public async Task<TResponse> Execute<TRequest, TResponse>(
        TRequest request,
        THandler handler,
        Func<TRequest, CancellationToken, Task<TResponse>> next,
        CancellationToken cancellationToken = default)
    {
        if (request is MyRequest myRequest)
        {
            var validationResult = await _validator.ValidateAsync(myRequest, cancellationToken);
            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }
        }

        return await next(request, cancellationToken);
    }
}

// Register
services.AddPipelines(options =>
{
    options.AddAssemblies(typeof(MyHandler).Assembly);
    options.AddOpenBehavior(typeof(ValidationBehavior<>));
});
```

## Advanced Usage

### Multiple Behaviors

You can register multiple behaviors, and they will be executed in order (FIFO):

```csharp
services.AddPipelines(options =>
{
    options.AddAssemblies(typeof(MyHandler).Assembly);
    options.AddBehavior<LoggingBehavior>();
    options.AddBehavior<ExceptionHandlingBehavior>();
    options.AddBehavior<CachingBehavior>();
});
```

Execution order:
1. LoggingBehavior
2. ExceptionHandlingBehavior
3. CachingBehavior
4. Handler
5. CachingBehavior (return)
6. ExceptionHandlingBehavior (return)
7. LoggingBehavior (return)

### Scanning Multiple Assemblies

```csharp
services.AddPipelines(options =>
{
    options.AddAssemblies(
        typeof(MyHandler).Assembly,
        typeof(OtherHandler).Assembly
    );
});
```

### Dependency Injection with Handlers

Handlers and behaviors are registered as transient services, so they can depend on any service from the DI container:

```csharp
public class CreateUserHandler : IHandler<CreateUserRequest, CreateUserResponse>
{
    private readonly IUserRepository _repository;
    private readonly IUserValidator _validator;
    private readonly INotificationService _notifications;

    public CreateUserHandler(
        IUserRepository repository,
        IUserValidator validator,
        INotificationService notifications)
    {
        _repository = repository;
        _validator = validator;
        _notifications = notifications;
    }

    public async Task<CreateUserResponse> Handle(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAsync(request, cancellationToken);
        var user = await _repository.CreateUserAsync(request, cancellationToken);
        await _notifications.SendWelcomeEmailAsync(user.Email, cancellationToken);
        
        return new CreateUserResponse { UserId = user.Id };
    }
}
```

## API Reference

### IPipeline Interface

```csharp
public interface IPipeline
{
    // Execute with request and response
    Task<TResponse> Execute<THandler, TRequest, TResponse>(
        TRequest request,
        CancellationToken cancellationToken = default)
        where THandler : IHandler<TRequest, TResponse>;

    // Execute without request, with response
    Task<TResponse> Execute<THandler, TResponse>(
        CancellationToken cancellationToken = default)
        where THandler : IHandler<TResponse>;

    // Execute with request, empty result
    Task Execute<THandler, TRequest>(
        TRequest request,
        CancellationToken cancellationToken = default)
        where THandler : IHandler<TRequest, EmptyResult>;

    // Execute without request, empty result
    Task Execute<THandler>(
        CancellationToken cancellationToken = default)
        where THandler : IHandler<EmptyResult>;
}
```

### IHandler Interface

```csharp
// Handler with request and response
public interface IHandler<TRequest, TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken = default);
}

// Handler without request, with response
public interface IHandler<TResponse>
{
    Task<TResponse> Handle(CancellationToken cancellationToken = default);
}
```

### IBehavior Interface

```csharp
// Global behavior
public interface IBehavior
{
    Task<TResponse> Execute<TRequest, TResponse>(
        TRequest request,
        Func<TRequest, CancellationToken, Task<TResponse>> next,
        CancellationToken cancellationToken = default);
}

// Handler-specific behavior
public interface IBehavior<THandler>
{
    Task<TResponse> Execute<TRequest, TResponse>(
        TRequest request,
        THandler handler,
        Func<TRequest, CancellationToken, Task<TResponse>> next,
        CancellationToken cancellationToken = default);
}
```

### RegistrationOptions

```csharp
services.AddPipelines(options =>
{
    // Add assemblies to scan for handlers
    options.AddAssemblies(params Assembly[] assemblies);

    // Add a global behavior
    options.AddBehavior<TBehavior>() where TBehavior : class, IBehavior;

    // Add an open generic behavior
    options.AddOpenBehavior(System.Type behavior);
});
```

## Common Patterns

### Logging Behavior

```csharp
public class LoggingBehavior : IBehavior
{
    private readonly ILogger<LoggingBehavior> _logger;

    public LoggingBehavior(ILogger<LoggingBehavior> logger) => _logger = logger;

    public async Task<TResponse> Execute<TRequest, TResponse>(
        TRequest request,
        Func<TRequest, CancellationToken, Task<TResponse>> next,
        CancellationToken cancellationToken = default)
    {
        var requestType = typeof(TRequest).Name;
        var responseType = typeof(TResponse).Name;
        
        _logger.LogInformation($"Starting {requestType} -> {responseType}");
        var startTime = DateTime.UtcNow;
        
        try
        {
            var result = await next(request, cancellationToken);
            var duration = DateTime.UtcNow - startTime;
            _logger.LogInformation($"Completed {requestType} -> {responseType} in {duration.TotalMilliseconds}ms");
            return result;
        }
        catch (Exception ex)
        {
            var duration = DateTime.UtcNow - startTime;
            _logger.LogError(ex, $"Failed {requestType} -> {responseType} after {duration.TotalMilliseconds}ms");
            throw;
        }
    }
}
```

### Caching Behavior

```csharp
public class CachingBehavior : IBehavior
{
    private readonly IMemoryCache _cache;

    public CachingBehavior(IMemoryCache cache) => _cache = cache;

    public async Task<TResponse> Execute<TRequest, TResponse>(
        TRequest request,
        Func<TRequest, CancellationToken, Task<TResponse>> next,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = $"{typeof(TRequest).Name}:{request?.GetHashCode()}";
        
        if (_cache.TryGetValue(cacheKey, out TResponse cachedResult))
        {
            return cachedResult;
        }

        var result = await next(request, cancellationToken);
        _cache.Set(cacheKey, result, TimeSpan.FromMinutes(5));
        
        return result;
    }
}
```

### Exception Handling Behavior

```csharp
public class ExceptionHandlingBehavior : IBehavior
{
    private readonly ILogger<ExceptionHandlingBehavior> _logger;

    public ExceptionHandlingBehavior(ILogger<ExceptionHandlingBehavior> logger) => _logger = logger;

    public async Task<TResponse> Execute<TRequest, TResponse>(
        TRequest request,
        Func<TRequest, CancellationToken, Task<TResponse>> next,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await next(request, cancellationToken);
        }
        catch (ValidationException ex)
        {
            _logger.LogWarning(ex, "Validation failed");
            throw;
        }
        catch (NotFoundException ex)
        {
            _logger.LogWarning(ex, "Resource not found");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error");
            throw;
        }
    }
}
```

## Target Frameworks

- .NET Framework 4.6.1
- .NET Standard 2.1
- .NET Core 3.1+

## Dependencies

- Microsoft.Extensions.DependencyInjection (6.0.1+)

## Author

**Bryan Zarbhanelian**  
Sherlock Software Development

## License

This project is licensed under the **MIT License**. 

Copyright (c) 2024 Bryan Zarbhanelian, Sherlock Software Development

See the LICENSE file in the repository root for the full license text.

## Contributing

Contributions are welcome! Please feel free to submit a pull request or open an issue.

## Azure DevOps Wiki

Project documentation is available in the Azure DevOps Wiki: https://sherlocksoftwaredevelopment.visualstudio.com/Enterprise/_wiki/wikis/Pipelines/1/README
