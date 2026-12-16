package com.avgogames.codesprout.core.model

/** The four ways Sprout can face. Screen coordinates: x grows right, y grows down. */
enum class Direction(val dx: Int, val dy: Int) {
    UP(0, -1),
    RIGHT(1, 0),
    DOWN(0, 1),
    LEFT(-1, 0),
    ;

    fun turnLeft(): Direction = entries[(ordinal + 3) % 4]

    fun turnRight(): Direction = entries[(ordinal + 1) % 4]

    /** Clockwise quarter turns from [UP]; used to draw the robot's rotation. */
    val quarterTurns: Int get() = ordinal
}

/** A square on the board. */
data class Cell(val x: Int, val y: Int) {
    operator fun plus(direction: Direction): Cell = Cell(x + direction.dx, y + direction.dy)
}
