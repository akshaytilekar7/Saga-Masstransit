using System;
using System.Collections.Generic;
using System.Text;

namespace EC.ScreeningService;

public sealed class RabbitMqSettings
{
    public required string Uri { get; init; }
    public required string UserName { get; init; }
    public required string Password { get; init; }
}