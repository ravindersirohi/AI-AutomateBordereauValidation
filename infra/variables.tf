
// variables file for AWS region configuration

variable "region" {
  type    = string
  default = "eu-west-2"
}

variable "app" {
  description = "Enter the name of the app (lower case characters only)"
  default     = "bordereau-mrc-validation"
}

variable "environment" {
  description = "Enter the name of the environment (lower case characters only) e.g. dev, sbx, prd"
  default     = "sbx"
}

variable "image_tag" {
  type    = string
  default = "dummy"
}

variable "bedrock_profile_arn" {
  type        = string
  description = "Bedrock inference profile ARN for Anthropic model"
}