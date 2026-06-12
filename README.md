# Bordereau MRC Validation

Lightweight .NET worker to validate Bordereau CSV files and produce structured results for MRC processing.

## Architecture Diagram

High-level architecture diagram of the Bordereau validation automation via Claud LLM on AWS BedRock.
![Architecture](Architecture-BordereauxValidation.png)

**Project Overview**
- **Purpose:** Validate Bordereau CSV rows, emit row-level errors/warnings, and produce JSON error outputs for downstream processing.
- **Language:** C# (.NET 10)
- **Repo layout:** See the Project Structure section.

**Requirements**
- **.NET SDK:** 10.0 or later
- **Docker:** optional (for container builds)
- **Terraform / AWS CLI:** optional (for infra in infra/)

**Quick Start (local)**
1. Restore and build the worker:

```bash
dotnet build source/ValidateBordereauAndMRC/ValidateBordereauAndMRC.csproj
```

2. Run the worker from the project folder:

```bash
dotnet run --project source/ValidateBordereauAndMRC/ValidateBordereauAndMRC.csproj
```

3. Sample input files are in the data folder. Use the files in [data/incoming](data/incoming) or [data/bordereau/incoming](data/bordereau/incoming) to exercise validation.

**Docker (optional)**
- Build the image from the `source/ValidateBordereauAndMRC` folder:

```bash
docker build -t bordereau-validator:latest -f source/ValidateBordereauAndMRC/Dockerfile source/ValidateBordereauAndMRC
```

**Infrastructure**
- The `infra/` folder contains Terraform configurations used to provision AWS resources (ECR, IAM, S3, VPC, etc.). This is optional for local validation.
- Typical steps (if you intend to deploy):

```bash
cd infra
terraform init
terraform plan
terraform apply
```

Make sure AWS credentials are configured (`AWS_PROFILE`, `AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY`) before running Terraform.

**Data Samples & Outputs**
- Incoming CSV samples: [data/incoming](data/incoming) and [data/bordereau/incoming](data/bordereau/incoming)
- Error outputs: [data/bordereau/errors](data/bordereau/errors) contains example JSON error outputs.

**Project Structure**
- **source/ValidateBordereauAndMRC/**: application source and Dockerfile
- **infra/**: Terraform configurations for cloud deployment
- **data/**: sample CSVs, incoming files, and expected error outputs

**How it works (high level)**
- The worker reads incoming Bordereau CSV(s), validates each row against business rules, and writes a JSON summary of errors/warnings suitable for downstream processing or human review.

**Testing & Development notes**
- You can iterate locally by editing files under source/ and re-running `dotnet run`.
- The project uses simple file-based sample inputs for easy reproduction.

**Validation Rules — Examples**
- Rule: required columns — each CSV row must include `PolicyNumber`, `Premium`, and `CoverageStartDate`. Missing required columns produce a `MissingColumn` error for that row.
- Rule: numeric checks — `Premium` must be a non-negative decimal; invalid values produce a `InvalidNumber` error.
- Rule: date checks — `CoverageStartDate` must be a valid ISO date; future dates produce a `SuspiciousDate` warning.
- Rule: business rules — duplicate `PolicyNumber` per file emits a `DuplicatePolicy` warning.

Example JSON error output (one row):

```json
{
	"rowIndex": 12,
	"errors": [
		{ "code": "MissingColumn", "column": "Premium", "message": "Premium is required" }
	],
	"warnings": []
}
```

**Example: run validation on a sample CSV**
1. Place `BordereauValidSample.csv` or `BordereauInvalidSample.csv` in the `data/incoming` folder, or upload them to an S3 bucket the worker can access.
2. The worker reads S3 event details from environment variables `S3_BUCKET` and `S3_OBJECT_KEY`.

Run locally by setting those environment variables and launching the worker:

Linux/macOS (bash):

```bash
export S3_BUCKET=my-bucket
export S3_OBJECT_KEY=bordereau/incoming/BordereauInvalidSample.csv
dotnet run --project source/ValidateBordereauAndMRC/ValidateBordereauAndMRC.csproj
```

Windows PowerShell:

```powershell
$env:S3_BUCKET = "my-bucket"
$env:S3_OBJECT_KEY = "bordereau/incoming/BordereauInvalidSample.csv"
dotnet run --project source/ValidateBordereauAndMRC/ValidateBordereauAndMRC.csproj
```

When the worker runs it will:
- Fetch the CSV from `s3://<S3_BUCKET>/<S3_OBJECT_KEY>`
- Run validation via the `BordereauLLMService`
- If invalid, save a JSON error to `bordereau/errors/<YYYYMMDD>/<filename>.json` in the same bucket
- Move the original CSV to `bordereau/processed/` (on success) or `bordereau/failed/` (on failure)

**CI Example (GitHub Actions)**
Save a file like `.github/workflows/ci.yml` to run build and basic validation on PRs:

```yaml
name: CI
on: [push, pull_request]
jobs:
	build:
		runs-on: ubuntu-latest
		steps:
			- uses: actions/checkout@v4
			- name: Setup .NET
				uses: actions/setup-dotnet@v4
				with:
					dotnet-version: '10.0.x'
			- name: Restore & Build
				run: dotnet build source/ValidateBordereauAndMRC/ValidateBordereauAndMRC.csproj --configuration Release
			- name: Run unit tests
				run: dotnet test
```

**Terraform / Infra notes**
- The `infra/` directory contains Terraform code to provision AWS resources. Common variables to configure before `terraform apply`:

- `aws_region` — target AWS region (e.g., `eu-west-1`)
- `ecr_repository_name` — container repo name for built images
- `s3_tfstate_bucket` — bucket for remote state (if used)

Example minimal `terraform.tfvars`:

```hcl
aws_region = "eu-west-1"
ecr_repository_name = "bordereau-validator"
s3_tfstate_bucket = "my-terraform-state-bucket"
```

**Logging & Outputs**
- Error files are JSON and written to `data/bordereau/errors/` by default in sample runs.
- Logs are emitted to console; configure `appsettings.json` under `source/ValidateBordereauAndMRC` to change log level/output.

**S3 flow summary**
- Input: worker expects `S3_BUCKET` and `S3_OBJECT_KEY` env vars (usually from an event bridge or Lambda trigger in production).
- Error output: `bordereau/errors/<YYYYMMDD>/<filename>.json`.
- File movement: original file is copied to either `bordereau/processed/` or `bordereau/failed/` and the original deleted.

**Next steps I can help with**
- Add a concrete CLI argument reference by extracting option names from `Program.cs`.
- Add CI step to run a sample validation and verify output file contents.
- Generate a sample `terraform.tfvars.example` in `infra/`.


**Contributing**
- Open an issue or pull request describing the change. Keep changes focused and include tests or sample inputs when possible.

**Contact**
- Repository maintainer: check the project owner or your team contact.

---
Generated README to help get started. If you want, I can expand sections (detailed API usage, CI steps, or deployment examples).
