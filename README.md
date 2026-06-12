# Bordereau Validation

A lightweight **LLM‑powered worker service** (using **Claude Haiku 4.5 on AWS Bedrock**) running on **AWS ECS Fargate**.  
It automatically **validates bordereau files** uploaded to **Amazon S3** and generates a **structured response message** with **machine‑readable outputs** suitable for downstream **MRC and contract processing**.

## Architecture Diagram

High‑level architecture diagram showing the end‑to‑end **Bordereau Validation Workflow** powered by the **Claude Haiku 4.5 LLM on AWS Bedrock**.

![Architecture](Architecture-BordereauxValidation.png)


The `workflow` includes:
- **Amazon S3** as the ingestion point for incoming bordereau files.
- **Amazon EventBridge** to route file‑created events into the validation pipeline.
- **AWS ECS Fargate** running a lightweight LLM‑powered worker service.
- **AWS Bedrock (Claude Haiku 4.5)** for semantic validation, header mapping, and structured error generation.
- **Deterministic validation logic** executed within the worker container.
- **Structured validation results** written back to S3 for downstream consumption.
- **Failed or invalid files** automatically moved to a dedicated **error output** location in S3 for review and reprocessing.
- **EventBridge events** emitted for validation status updates and downstream MRC/contract processing workflows.

**Project Overview**
- **Purpose:** Validate Bordereau CSV rows via LLM, emit row-level errors/warnings, and produce JSON error outputs for downstream processing.
- **Language:** C# (.NET 10)
- **Repo layout:** See the Project Structure section.

**Requirements**
- **.NET SDK:** 10.0 or later
- **Docker:** optional (for container builds)
- **Terraform / AWS CLI:** 1.6+

**Quick Start (local)**
1. Restore and build the worker:

```bash
dotnet build source/ValidateBordereau/ValidateBordereau.csproj
```

2. Run the worker from the project folder:

```bash
dotnet run --project source/ValidateBordereau/ValidateBordereau.csproj
```

3. Sample input files are in the data folder. Use the files in [data/incoming](data/incoming) or [data/bordereau/incoming](data/bordereau/incoming) to exercise validation.

**Docker (optional)**
- Build the image from the `source/ValidateBordereau` folder:

```bash
docker build -t bordereau-validator:latest -f source/ValidateBordereau/Dockerfile source/ValidateBordereau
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
dotnet run --project source/ValidateBordereau/ValidateBordereau.csproj
```

Windows PowerShell:

```powershell
$env:S3_BUCKET = "my-bucket"
$env:S3_OBJECT_KEY = "bordereau/incoming/BordereauInvalidSample.csv"
dotnet run --project source/ValidateBordereau/ValidateBordereau.csproj
```

When the worker runs it will:
- Fetch the CSV from `s3://<S3_BUCKET>/<S3_OBJECT_KEY>`
- Run validation via the `BordereauLLMService` which prepares the prompt and calls the Claud Hainku 4.5 model. 
- If invalid, save a JSON error to `bordereau/errors/<YYYYMMDD>/<filename>.json` in the same bucket
- Move the original CSV to `bordereau/processed/` (on success) or `bordereau/failed/` (on failure)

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

AWS `SSO‑based local profile configuration` that enables secure , ephemeral authentication for local debugging while eliminating the need for static access keys:

```
{
  "profiles": {
    "ValidateBordereau": {
      "commandName": "Project",
      "environmentVariables": {
        "DOTNET_ENVIRONMENT": "Development",
        "AWS_PROFILE": "YourAwsProfileName",
        "AWS_REGION": "eu-west-2",
        "S3_BUCKET": "s3-bucket-name",
        "S3_OBJECT_KEY": "bordereau/incomming/BordereauSampleData.csv",
        "BEDROCK_PROFILE_ARN": "BedrockProfileARN",
        "BEDROCK_MAX_TOKENS": "2048",
        "BEDROCK_TEMPERATURE": "0.0"
      },
      "dotnetRunMessages": true
    },
    "Container (Dockerfile)": {
      "commandName": "Docker"
    }
  },
  "$schema": "https://json.schemastore.org/launchsettings.json"
}
```

## CI/CD and Infrastructure Provisioning

The platform uses **GitHub Actions** for continuous integration and deployment, with automated pipelines for building, testing, and deploying the ECS worker service.  
Infrastructure is provisioned and managed using **Terraform**, ensuring consistent, repeatable, and version‑controlled AWS environments.

The CI/CD workflow includes:
- Building and scanning container images
- Publishing images to Amazon ECR
- Applying Terraform plans for infrastructure updates
- Deploying new ECS task definitions to the Fargate service
- Running post‑deployment validation checks


**Logging & Outputs**
- Error files are JSON and written to `data/bordereau/errors/` by default in sample runs.
- Logs are emitted to console; configure `appsettings.json` under `source/ValidateBordereau` to change log level/output.

**S3 flow summary**
- Input: worker expects `S3_BUCKET` and `S3_OBJECT_KEY` env vars (usually from an event bridge or Lambda trigger in production).
- Error output: `bordereau/errors/<YYYYMMDD>/<filename>.json`.
- File movement: original file is copied to either `bordereau/processed/` or `bordereau/failed/` and the original deleted.

## References

- [AWS Elastic Container Service Documentation](https://docs.aws.amazon.com/AmazonECS/latest/developerguide/Welcome.html)
- [AWS Amazon CloudWatch Documentation](https://docs.aws.amazon.com/AmazonCloudWatch/latest/monitoring/WhatIsCloudWatch.html)
- [Terraform Documentation](https://developer.hashicorp.com/terraform)

**Contact**
- Repository maintainer: check the project owner or your team contact.

---
