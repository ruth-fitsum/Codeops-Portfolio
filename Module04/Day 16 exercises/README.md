# Day 16 — Real-Time Order Updates with SignalR

## Multi-Instance Behavior & Scaling Fix

Running two instances of this API behind a load balancer breaks both **group membership tracking** and **group broadcasts** when connection state is held only in single-process memory. Because each SignalR hub connection is sticky to a single web server instance for its lifetime, a client connected to Instance A that calls `Watch(orderId)` only registers that connection in Instance A's local group map, and a status update broadcast from Instance B (`IHubContext<OrderHub>.Clients.Group(...)`) will not reach connections parked on Instance A.

The fix is called a **SignalR backplane** (such as the **Redis backplane** via `StackExchange.Redis` or **Azure SignalR Service**). A backplane distributes group management commands, connection events, and group/user/broadcast messages across all API instances through a shared pub/sub broker so any instance can push updates to clients connected to any other instance.

## One-Line Answers
- **Why scope `OnMessageReceived` query-string token extraction to `/hubs`?** Because WebSockets and SSE clients often cannot set custom `Authorization` headers, while putting bearer tokens in query strings for normal REST endpoints risks leaking credentials into logs, proxies, and browser history.
- **What do you miss if you don't refetch the order over HTTP after reconnecting?** You miss any order status transitions or details that occurred during the window while the client was disconnected.
