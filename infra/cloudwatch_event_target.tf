resource "aws_cloudwatch_event_target" "bordereau_ecs_target" {
  rule      = aws_cloudwatch_event_rule.bordereau_upload.name
  target_id = "ecs-bordereau-validator"

  arn      = aws_ecs_cluster.main.arn
  role_arn = aws_iam_role.eventbridge_to_ecs.arn

  ecs_target {
    task_definition_arn = aws_ecs_task_definition.fargate.arn
    launch_type         = "FARGATE"

    network_configuration {
      subnets          = aws_subnet.public[*].id
      security_groups  = [aws_security_group.ecs.id]
      assign_public_ip = true
    }

    task_count = 1
  }

  input = jsonencode({
    containerOverrides = [{
      name = "ecs-task-${var.app}-${var.environment}-container"
      environment = [
        {
          name  = "S3_OBJECT_KEY"
          value = "$.detail.object.key"
        },
        {
          name  = "S3_BUCKET"
          value = aws_s3_bucket.bordereau_mrc.bucket
        }
      ]
    }]
  })
}

resource "aws_cloudwatch_event_target" "mrc_ecs_target" {
  rule      = aws_cloudwatch_event_rule.mrc_upload.name
  target_id = "ecs-mrc-validator"

  arn      = aws_ecs_cluster.main.arn
  role_arn = aws_iam_role.eventbridge_to_ecs.arn

  ecs_target {
    task_definition_arn = aws_ecs_task_definition.fargate.arn
    launch_type         = "FARGATE"

    network_configuration {
      subnets          = aws_subnet.public[*].id
      security_groups  = [aws_security_group.ecs.id]
      assign_public_ip = true
    }

    task_count = 1
  }

  input = jsonencode({
    containerOverrides = [{
      name = "ecs-task-${var.app}-${var.environment}-container"
      environment = [
        {
          name  = "S3_OBJECT_KEY"
          value = "$.detail.object.key"
        },
        {
          name  = "S3_BUCKET"
          value = aws_s3_bucket.bordereau_mrc.bucket
        }
      ]
    }]
  })

}
