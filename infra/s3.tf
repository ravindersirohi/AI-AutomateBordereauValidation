resource "aws_s3_bucket" "bordereau_mrc" {
  bucket = "s3-${var.app}-${var.environment}"
  tags   = local.tags
}

resource "aws_s3_bucket_versioning" "versioning" {
  bucket = aws_s3_bucket.bordereau_mrc.id

  versioning_configuration {
    status = "Enabled"
  }
}

# Enable S3 → EventBridge notifications
resource "aws_s3_bucket_notification" "eventbridge" {
  bucket      = aws_s3_bucket.bordereau_mrc.id
  eventbridge = true
}

resource "aws_s3_bucket_lifecycle_configuration" "lifecycle" {
  bucket = aws_s3_bucket.bordereau_mrc.id

  rule {
    id     = "cleanup-errors"
    status = "Enabled"

    filter {
      prefix = "errors/"
    }

    expiration {
      days = 30
    }
  }

  rule {
    id     = "archive-validated"
    status = "Enabled"

    filter {
      prefix = "validated/"
    }

    transition {
      days          = 90
      storage_class = "GLACIER"
    }
  }
}

resource "aws_cloudwatch_event_rule" "bordereau_upload" {
  name        = "bordereau-upload-${var.environment}"
  description = "Trigger ECS validator when a bordereau file is uploaded"
  tags        = local.tags
  event_pattern = jsonencode({
    "source" : ["aws.s3"],
    "detail-type" : ["Object Created"],
    "detail" : {
      "bucket" : {
        "name" : [aws_s3_bucket.bordereau_mrc.bucket]
      },
      "object" : {
        "key" : [{
          "prefix" : "bordereau/incoming/"
        }]
      }
    }
  })
}

resource "aws_cloudwatch_event_rule" "mrc_upload" {
  name        = "mrc-upload-${var.environment}"
  description = "Trigger ECS validator when an MRC file is uploaded"
  tags        = local.tags
  event_pattern = jsonencode({
    "source" : ["aws.s3"],
    "detail-type" : ["Object Created"],
    "detail" : {
      "bucket" : {
        "name" : [aws_s3_bucket.bordereau_mrc.bucket]
      },
      "object" : {
        "key" : [{
          "prefix" : "mrc/incoming/"
        }]
      }
    }
  })
}


