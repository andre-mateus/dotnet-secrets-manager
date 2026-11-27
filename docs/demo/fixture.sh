#!/bin/sh
# Builds a fake solution ("Contoso Orders") with fake user-secrets, for screenshots and recordings of dsm.
#
#   sh docs/demo/fixture.sh <new folder>
#
# Creates <folder>/work (the solution) and <folder>/home (a stand-in for the home folder, holding the secrets files).
# Run dsm with HOME and XDG_CONFIG_HOME pointing into <folder>/home and it never touches your real secrets.
# Every value is an obvious placeholder ("demo-...-not-real") on a reserved .test domain, so nothing here can be
# mistaken for, or work as, a real credential, and secret scanners have nothing to flag.
set -eu

[ $# -eq 1 ] || { echo "usage: sh fixture.sh <new folder>" >&2; exit 2; }
root=$1
[ ! -e "$root" ] || { echo "$root already exists; give a folder that does not" >&2; exit 2; }

work="$root/work"
secrets="$root/home/.microsoft/usersecrets"
api_id=6f1c2d0e-3a4b-4c5d-8e9f-0a1b2c3d4e5f
worker_id=b7e4a1c9-52d3-4f60-9a18-3c7d5e2f8b04

project() { # name sdk [user secrets id]
  mkdir -p "$work/src/$1"
  {
    echo "<Project Sdk=\"$2\">"
    echo
    echo "  <PropertyGroup>"
    echo "    <TargetFramework>net11.0</TargetFramework>"
    echo "    <Nullable>enable</Nullable>"
    echo "    <ImplicitUsings>enable</ImplicitUsings>"
    [ -z "${3:-}" ] || echo "    <UserSecretsId>$3</UserSecretsId>"
    echo "  </PropertyGroup>"
    echo
    echo "</Project>"
  } > "$work/src/$1/$1.csproj"
}

project Contoso.Orders.Api    Microsoft.NET.Sdk.Web    "$api_id"
project Contoso.Orders.Worker Microsoft.NET.Sdk.Worker "$worker_id"
project Contoso.Orders.Web    Microsoft.NET.Sdk.Web    # no secrets yet: shows the "create an id" path
project Contoso.Orders.Shared Microsoft.NET.Sdk

cat > "$work/Contoso.Orders.slnx" <<'EOF'
<Solution>
  <Folder Name="/src/">
    <Project Path="src/Contoso.Orders.Api/Contoso.Orders.Api.csproj" />
    <Project Path="src/Contoso.Orders.Worker/Contoso.Orders.Worker.csproj" />
    <Project Path="src/Contoso.Orders.Web/Contoso.Orders.Web.csproj" />
    <Project Path="src/Contoso.Orders.Shared/Contoso.Orders.Shared.csproj" />
  </Folder>
</Solution>
EOF

mkdir -p "$secrets/$api_id" "$secrets/$worker_id"

# Nested style, with comments: dsm keeps both when it edits.
cat > "$secrets/$api_id/secrets.json" <<'EOF'
{
  // Local SQL Server used while developing the Orders API
  "ConnectionStrings": {
    "OrdersDb": "Server=localhost,1433;Database=Orders;User Id=orders_app;Password=demo-password-not-real;TrustServerCertificate=True"
  },
  "Jwt": {
    "Issuer": "https://auth.contoso.test",
    "Audience": "contoso-orders-api",
    "SigningKey": "demo-signing-key-not-real-0000000000000000",
    "ExpiryMinutes": 60
  },
  // Payment provider sandbox
  "Payments": {
    "ApiKey": "demo-payments-key-not-real",
    "WebhookSecret": "demo-webhook-secret-not-real",
    "UseSandbox": true
  },
  "Email": {
    "Host": "smtp.contoso.test",
    "Port": 587,
    "Password": "demo-smtp-password-not-real"
  },
  "Cors": {
    "AllowedOrigins": ["https://localhost:5173", "https://orders.contoso.test"]
  },
  "Features": {
    "BetaCheckout": true
  }
}
EOF

# Flat "A:B" style: dsm keeps this layout too.
cat > "$secrets/$worker_id/secrets.json" <<'EOF'
{
  "ServiceBus:ConnectionString": "Endpoint=sb://contoso-demo.servicebus.test/;SharedAccessKeyName=demo;SharedAccessKey=demo-key-not-real",
  "ServiceBus:QueueName": "orders-created",
  "Worker:BatchSize": 50,
  "Worker:PollSeconds": 15,
  "Storage:ConnectionString": "UseDevelopmentStorage=true",
  "Smtp:Password": "demo-smtp-password-not-real"
}
EOF

echo "fixture ready: $root"
