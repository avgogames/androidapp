package com.avgogames.codesprout.core.model

/** What a square of the garden is made of. Only [PATH] can be walked on. */
enum class Tile(val walkable: Boolean) {
    PATH(true),
    HEDGE(false),
    WATER(false),
}

/**
 * An immutable puzzle board. Everything outside the grid counts as hedge, so maps do not need a
 * border row.
 */
class Board(
    val width: Int,
    val height: Int,
    private val tiles: List<Tile>,
    val start: Cell,
    val startFacing: Direction,
    val goal: Cell,
    val seeds: Set<Cell>,
) {
    init {
        require(width > 0 && height > 0) { "Board must not be empty" }
        require(tiles.size == width * height) { "Expected ${width * height} tiles, got ${tiles.size}" }
        require(isWalkable(start)) { "Start $start must be on the path" }
        require(isWalkable(goal)) { "Goal $goal must be on the path" }
        require(seeds.all(::isWalkable)) { "Every seed must be on the path" }
    }

    fun contains(cell: Cell): Boolean = cell.x in 0 until width && cell.y in 0 until height

    fun tileAt(cell: Cell): Tile = if (contains(cell)) tiles[cell.y * width + cell.x] else Tile.HEDGE

    fun isWalkable(cell: Cell): Boolean = tileAt(cell).walkable

    companion object {
        /**
         * Parses a text map. One string per row, all the same length:
         * `.` path, `#` hedge, `~` water, `S` start, `G` goal (flower pot), `*` seed,
         * `@` start and goal on the same square.
         */
        fun parse(rows: List<String>, facing: Direction): Board {
            require(rows.isNotEmpty()) { "Map has no rows" }
            val width = rows.first().length
            require(rows.all { it.length == width }) { "All map rows must have the same length" }
            var start: Cell? = null
            var goal: Cell? = null
            val seeds = mutableSetOf<Cell>()
            val tiles = ArrayList<Tile>(width * rows.size)
            rows.forEachIndexed { y, row ->
                row.forEachIndexed { x, char ->
                    val cell = Cell(x, y)
                    tiles += when (char) {
                        '#' -> Tile.HEDGE
                        '~' -> Tile.WATER
                        '.' -> Tile.PATH
                        'S' -> Tile.PATH.also { start = cell }
                        'G' -> Tile.PATH.also { goal = cell }
                        '@' -> Tile.PATH.also { start = cell; goal = cell }
                        '*' -> Tile.PATH.also { seeds += cell }
                        else -> throw IllegalArgumentException("Unknown map character '$char' at $cell")
                    }
                }
            }
            return Board(
                width = width,
                height = rows.size,
                tiles = tiles,
                start = requireNotNull(start) { "Map has no start (S or @)" },
                startFacing = facing,
                goal = requireNotNull(goal) { "Map has no goal (G or @)" },
                seeds = seeds,
            )
        }
    }
}
