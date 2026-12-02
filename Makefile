.DEFAULT_GOAL := help
.PHONY: help setup db-up db-down api web dev build test format check

help: ## List the available commands
	@grep -E '^[a-z-]+:.*##' $(MAKEFILE_LIST) | awk -F ':.*## ' '{printf "  make %-10s %s\n", $$1, $$2}'

setup: ## Install the dependencies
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
