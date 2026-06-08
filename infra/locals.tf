locals {
  tags = {
    project     = "Bordereau MRC Validation"
    description = "Terraform-managed infrastructure for the Bordereau MRC Validation project"
    environment = var.environment
    application = var.app
  }
}