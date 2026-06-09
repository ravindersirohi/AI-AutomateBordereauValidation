resource "aws_ecr_repository" "ecr" {
  name                 = "ecr-${var.app}-sbx"
  image_tag_mutability = "IMMUTABLE"
  tags                 = local.tags
  image_scanning_configuration {
    scan_on_push = true
  }

  encryption_configuration {
    encryption_type = "AES256"
  }

}