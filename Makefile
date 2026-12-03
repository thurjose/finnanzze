.DEFAULT_GOAL := help
.PHONY: help setup db-up db-down api web dev build test format check migration migrate demo reset-access types preview vapid image

help: ## List the available commands
	@grep -E '^[a-z-]+:.*##' $(MAKEFILE_LIST) | awk -F ':.*## ' '{printf "  make %-13s %s\n", $$1, $$2}'

setup: ## Install the dependencies
	dotnet tool restore
	dotnet restore
	npm --prefix web ci

db-up: ## Start the local PostgreSQL and wait until it is ready
	docker compose up -d --wait

db-down: ## Stop the local PostgreSQL (the data is kept)
	docker compose down

api: ## Run the API with hot reload on http://localhost:5080
	dotnet watch --project src/Finnanzze.Api

web: ## Run the front-end with hot reload on http://localhost:5173
	npm --prefix web run dev

dev: db-up ## Start the database, the API and the front-end together
	$(MAKE) -j2 api web

migration: ## Create a migration: make migration name=AddBills
	dotnet ef migrations add $(name) --project src/Finnanzze.Api --output-dir Data/Migrations

migrate: db-up ## Apply the pending migrations to the local database
	dotnet ef database update --project src/Finnanzze.Api

demo: migrate ## Fill an empty local database with invented data
	dotnet run --project src/Finnanzze.Api -- seed-demo

reset-access: ## Create a new password and turn off the 2FA of the local account
	dotnet run --project src/Finnanzze.Api -- reset-access

vapid: ## Create the Web Push keys of this machine and keep them in the user-secrets
	dotnet run --project src/Finnanzze.Api -- vapid-keys | grep '^WebPush:' | while IFS='=' read -r key value; do \
		dotnet user-secrets set "$$key" "$$value" --project src/Finnanzze.Api > /dev/null; done
	@echo "Keys saved. Restart the API to turn the push notifications on."

types: ## Update the API types of the front-end after changing an endpoint
	UPDATE_OPENAPI=true dotnet test tests/Finnanzze.Api.IntegrationTests --filter OpenApiFileTests
	npm --prefix web run types

preview: db-up ## Run the built app at one address, as in production: http://localhost:5080
	npm --prefix web run build
	dotnet run --project src/Finnanzze.Api -- --webroot $(CURDIR)/web/dist

image: ## Build the Docker image for this machine, as finnanzze:local
	docker buildx build --tag finnanzze:local --load .

build: ## Build the API and the front-end
	dotnet build
	npm --prefix web run build

test: ## Run every test
	dotnet test
	npm --prefix web test

format: ## Fix the code formatting
	dotnet format
	npm --prefix web run format

check: ## Run the same checks as the CI
	dotnet build --configuration Release
	dotnet format --verify-no-changes
	dotnet test --configuration Release --no-build
	npm --prefix web run format:check
	npm --prefix web run lint
	npm --prefix web test
	npm --prefix web run build
