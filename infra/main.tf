resource "aws_ecs_cluster" "main" {
  name = "ecs-${var.app}-${var.environment}"
  tags = local.tags
}

# Security Group for ECS tasks
resource "aws_security_group" "ecs" {
  name        = "ecs-sg-${var.app}-${var.environment}"
  description = "${var.app} ECS security group"
  vpc_id      = aws_vpc.main.id
  tags        = local.tags

  egress {
    from_port   = 0
    to_port     = 0
    protocol    = "-1"
    cidr_blocks = ["0.0.0.0/0"]
  }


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

