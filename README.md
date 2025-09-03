# Event Sourcing with PostgreSQL and .NET

This project is a simple demo of implementing **Event Sourcing** in **.NET 8** using **PostgreSQL** as the event store.  
It manages bank accounts with commands like **open account**, **deposit**, and **withdraw**.

---

## 📌 What is Event Sourcing?

Event Sourcing is a pattern where the state of an entity is not stored as a single snapshot but instead as a **series of events**:

- Every change (`AccountOpened`, `MoneyDeposited`, `MoneyWithdrawn`) is captured as an **event**.  
- The current state is **rebuilt by replaying all events**.  
- This gives you a **full audit history** and the ability to replay or project data in different ways.

---

## 📂 Project Structure
EventSourcingApiDemo/
├─ Controllers/ # API Controllers (AccountsController)
├─ Domain/ # Aggregates & Events
├─ Repository/ # Repository logic
├─ Models/ # DTOs for API requests
├─ Program.cs # Startup & service registration
├─ appsettings.json # DB connection string

▶️ Run the Application
---
dotnet run
---
