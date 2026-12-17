
extends Node3D

@export var speed: float = 0.5

func _process(delta: float) -> void:
	position.y -= delta * speed


func start_transition() -> void:
	pass
