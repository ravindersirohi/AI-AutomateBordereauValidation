resource "aws_ecs_cluster" "main" {
  name = "ecs-${var.app}-${var.environment}"
  tags = local.tags
}


# CloudWatch Logs
resource "aws_cloudwatch_log_group" "ecs" {
  name              = "/ecs/${var.app}-${var.environment}"
  retention_in_days = 7
  tags              = local.tags
}

# ECS Task Definition (Fargate)
resource "aws_ecs_task_definition" "fargate" {
  family                   = "ecs-task-${var.app}-${var.environment}"
  network_mode             = "awsvpc"
  requires_compatibilities = ["FARGATE"]
  cpu                      = "512"
  memory                   = "1024"
  tags                     = local.tags

  execution_role_arn = aws_iam_role.ecs_execution.arn
  task_role_arn      = aws_iam_role.ecs_task.arn

  container_definitions = jsonencode([
    {
      name      = "ecs-task-${var.app}-${var.environment}-container"
      image     = "${aws_ecr_repository.ecr.repository_url}:${var.image_tag}"
      essential = true

      environment = [
        {
          name  = "BEDROCK_MODEL_ID"
          value = "anthropic.claude-3-5-haiku-20241022-v1:0"
        },
        {
          name  = "BEDROCK_MAX_TOKENS"
          value = "2048"
        },
        {
          name  = "BEDROCK_TEMPERATURE"
          value = "0.0"
        },
        {
          name  = "BEDROCK_CHUNK_SIZE"
          value = "300"
        }
      ]

      logConfiguration = {
        logDriver = "awslogs"
        options = {
          awslogs-group         = aws_cloudwatch_log_group.ecs.name
          awslogs-region        = var.region
          awslogs-stream-prefix = "ecs"
        }
      }
    }
  ])
}

resource "aws_ecs_service" "main" {
  name            = "ecs-service-${var.app}-${var.environment}"
  cluster         = aws_ecs_cluster.main.id
  task_definition = aws_ecs_task_definition.fargate.arn
  launch_type     = "FARGATE"
  desired_count   = 1

  network_configuration {
    subnets          = [aws_subnet.public.id]
    security_groups  = [aws_security_group.ecs.id]
    assign_public_ip = true
  }

  deployment_minimum_healthy_percent = 50
  deployment_maximum_percent         = 200

  propagate_tags = "SERVICE"

  tags = local.tags
}

