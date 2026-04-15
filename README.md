# Submissão Rinha de Backend 2025 - Rodrigo Antonio Zotto

## Tecnologias Utilizadas
- **.NET 9 (ASP.NET Core)**: Utilizando Minimal APIs para overhead mínimo.
- **System.Threading.Channels**: Implementação de fila em memória (Unbounded) para processamento assíncrono não bloqueante de persistência e integração.
- **Redis**: Cache de alta performance para o endpoint de sumário (GET /payments-summary).
- **PostgreSQL 16**: Armazenamento persistente com Dapper para queries ultra-rápidas.
- **Nginx**: Load Balancer configurado com Keep-Alive para otimização de sockets.

## Estratégia de Performance
A API responde `200 OK` imediatamente após o incremento no Redis e o despacho da tarefa para um Worker interno via `Channels`. Isso desacopla a latência da rede/disco do tempo de resposta percebido pelo cliente, garantindo um p99 estável mesmo sob restrição severa de CPU (0.40 per instance).

[Repositório com Código Fonte](https://github.com/rodrigozotto/rinha-backend-2025-dotnet)
